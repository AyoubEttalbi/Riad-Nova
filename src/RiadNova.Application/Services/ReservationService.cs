using System.Text.Encodings.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RiadNova.Application.Common;
using RiadNova.Application.Common.Exceptions;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Application.Mappings;
using RiadNova.Domain.Entities;
using RiadNova.Domain.Enums;

namespace RiadNova.Application.Services;

public class ReservationService(IAppDbContext db, IEmailQueue emailQueue, ILogger<ReservationService> logger)
    : IReservationService
{
    private const int MaxNights = 30;

    public async Task<PagedResult<ReservationDto>> SearchAsync(ReservationFilter filter, CancellationToken ct = default)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize is < 1 or > 100 ? 10 : filter.PageSize;

        var query = Query().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(reservation =>
                reservation.Reference.ToLower().Contains(search) ||
                reservation.Customer.FirstName.ToLower().Contains(search) ||
                reservation.Customer.LastName.ToLower().Contains(search) ||
                reservation.Customer.Email.ToLower().Contains(search));
        }

        if (filter.Status is not null)
            query = query.Where(reservation => reservation.Status == filter.Status);

        if (filter.From is not null)
            query = query.Where(reservation => reservation.CheckIn >= filter.From);

        if (filter.To is not null)
            query = query.Where(reservation => reservation.CheckOut <= filter.To);

        if (filter.CustomerId is not null)
            query = query.Where(reservation => reservation.CustomerId == filter.CustomerId);

        var total = await query.CountAsync(ct);
        var reservations = await ApplySort(query, filter.SortBy, filter.SortDescending)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return PagedResult<ReservationDto>.Create(
            reservations.Select(reservation => reservation.ToDto()).ToList(),
            page,
            pageSize,
            total);
    }

    public async Task<ReservationDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var reservation = await Query().FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Reservation", id);

        return reservation.ToDto();
    }

    public async Task<ReservationDto> GetByReferenceAsync(string reference, CancellationToken ct = default)
    {
        var reservation = await Query().FirstOrDefaultAsync(entity => entity.Reference == reference, ct)
            ?? throw NotFoundException.For("Reservation", reference);

        return reservation.ToDto();
    }

    public async Task<IReadOnlyList<ReservationDto>> GetByCustomerAsync(Guid customerId, CancellationToken ct = default)
    {
        var reservations = await Query()
            .Where(entity => entity.CustomerId == customerId)
            .OrderByDescending(entity => entity.CreatedAt)
            .ThenBy(entity => entity.Id)
            .ToListAsync(ct);

        return reservations.Select(reservation => reservation.ToDto()).ToList();
    }

    public async Task<ReservationDto> CreateAsync(CreateReservationRequest request, CancellationToken ct = default)
    {
        if (request.CustomerId is null)
            throw new BusinessRuleException("A reservation must have a customer.");

        if (request.RoomIds is null || request.RoomIds.Count == 0)
            throw new BusinessRuleException("A reservation must include at least one room.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.CheckIn < today)
            throw new BusinessRuleException("Check-in date cannot be in the past.");
        if (request.CheckOut <= request.CheckIn)
            throw new BusinessRuleException("Check-out date must be after check-in date.");

        var nights = request.CheckOut.DayNumber - request.CheckIn.DayNumber;
        if (nights > MaxNights)
            throw new BusinessRuleException($"A reservation cannot exceed {MaxNights} nights.");

        var customer = await db.Customers.FirstOrDefaultAsync(entity => entity.Id == request.CustomerId, ct)
            ?? throw NotFoundException.For("Customer", request.CustomerId);

        var roomIds = request.RoomIds.Distinct().ToList();
        var rooms = await db.Rooms
            .Include(room => room.RoomType)
            .Where(room => roomIds.Contains(room.Id))
            .ToListAsync(ct);

        if (rooms.Count != roomIds.Count)
            throw new BusinessRuleException("One or more selected rooms do not exist.");

        var unavailableRooms = rooms
            .Where(room => room.Status is RoomStatus.Maintenance or RoomStatus.Cleaning or RoomStatus.Occupied)
            .Select(room => room.Number)
            .ToList();
        if (unavailableRooms.Count > 0)
            throw new BusinessRuleException($"Room(s) are not available for booking: {string.Join(", ", unavailableRooms)}.");

        var transaction = await db.BeginBookingTransactionAsync(ct);
        Reservation reservation;
        try
        {
            var bookableRoomIds = await db.Rooms
                .Where(room => roomIds.Contains(room.Id)
                    && room.Status != RoomStatus.Maintenance
                    && room.Status != RoomStatus.Cleaning
                    && room.Status != RoomStatus.Occupied)
                .Select(room => room.Id)
                .ToListAsync(ct);
            if (bookableRoomIds.Count != roomIds.Count)
                throw new BusinessRuleException("One or more selected rooms are not available for booking.");

            var conflictingRooms = await db.ReservationRooms
                .Where(link =>
                    roomIds.Contains(link.RoomId) &&
                    link.Reservation.Status != ReservationStatus.Cancelled &&
                    link.Reservation.CheckIn < request.CheckOut &&
                    link.Reservation.CheckOut > request.CheckIn)
                .Select(link => link.Room.Number)
                .Distinct()
                .ToListAsync(ct);

            if (conflictingRooms.Count > 0)
                throw new BusinessRuleException($"Room(s) already booked for these dates: {string.Join(", ", conflictingRooms)}.");

            reservation = new Reservation
            {
                Reference = await GenerateReferenceAsync(ct),
                CustomerId = request.CustomerId.Value,
                Customer = customer,
                CheckIn = request.CheckIn,
                CheckOut = request.CheckOut,
                Status = ReservationStatus.Pending,
                Notes = request.Notes,
                TotalPrice = rooms.Sum(room => nights * room.RoomType.BasePrice),
                Rooms = rooms
                    .Select(room => new ReservationRoom
                    {
                        RoomId = room.Id,
                        Room = room,
                        PricePerNight = room.RoomType.BasePrice
                    })
                    .ToList()
            };

            db.Reservations.Add(reservation);
            await db.SaveChangesAsync(ct);

            if (transaction is not null)
                await transaction.CommitAsync(ct);
        }
        catch
        {
            if (transaction is not null)
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                }
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                try
                {
                    await transaction.DisposeAsync();
                }
                catch
                {
                }
            }
        }

        EnqueueConfirmationEmail(reservation.ToDto(), customer.Email);
        var dto = await GetByIdAsync(reservation.Id, ct);
        return dto;
    }

    public async Task<ReservationDto> UpdateStatusAsync(Guid id, ReservationStatus status, CancellationToken ct = default)
    {
        if (status == ReservationStatus.Cancelled)
        {
            await CancelAsync(id, ct);
            return await GetByIdAsync(id, ct);
        }

        var reservation = await db.Reservations
            .Include(entity => entity.Rooms)
            .Include(entity => entity.Payment)
            .FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Reservation", id);

        ValidateTransition(reservation.Status, status, reservation.Payment?.Status == PaymentStatus.Paid);

        reservation.Status = status;

        var roomIds = reservation.Rooms.Select(link => link.RoomId).ToList();
        if (status is ReservationStatus.CheckedIn or ReservationStatus.CheckedOut)
        {
            var roomStatus = status == ReservationStatus.CheckedIn ? RoomStatus.Occupied : RoomStatus.Available;
            var rooms = await db.Rooms.Where(room => roomIds.Contains(room.Id)).ToListAsync(ct);
            foreach (var room in rooms)
                room.Status = roomStatus;
        }

        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    private static void ValidateTransition(ReservationStatus current, ReservationStatus next, bool isPaid)
    {
        var allowed = current switch
        {
            ReservationStatus.Pending => next is ReservationStatus.Confirmed or ReservationStatus.CheckedIn,
            ReservationStatus.Confirmed => next == ReservationStatus.CheckedIn,
            ReservationStatus.CheckedIn => next == ReservationStatus.CheckedOut,
            _ => false
        };

        if (!allowed)
            throw new BusinessRuleException($"Cannot change reservation status from {current} to {next}.");

        if (next == ReservationStatus.CheckedIn && !isPaid)
            throw new BusinessRuleException("The reservation must be paid before check-in.");
    }

    public async Task CancelAsync(Guid id, CancellationToken ct = default)
    {
        var reservation = await db.Reservations
            .Include(entity => entity.Rooms)
            .Include(entity => entity.Payment)
            .FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Reservation", id);

        if (reservation.Status == ReservationStatus.Cancelled)
            throw new BusinessRuleException("Reservation is already cancelled.");
        if (reservation.Status == ReservationStatus.CheckedOut)
            throw new BusinessRuleException("A checked-out reservation cannot be cancelled.");
        if (reservation.Status == ReservationStatus.CheckedIn)
            throw new BusinessRuleException("A checked-in reservation cannot be cancelled; check it out first.");

        reservation.Status = ReservationStatus.Cancelled;

        var roomIds = reservation.Rooms.Select(link => link.RoomId).ToList();
        var rooms = await db.Rooms.Where(room => roomIds.Contains(room.Id)).ToListAsync(ct);
        foreach (var room in rooms)
            room.Status = RoomStatus.Available;

        if (reservation.Payment is { Status: PaymentStatus.Paid })
            reservation.Payment.Status = PaymentStatus.Refunded;

        await db.SaveChangesAsync(ct);
    }

    private static IQueryable<Reservation> ApplySort(IQueryable<Reservation> query, string? sortBy, bool descending)
    {
        var ordered = (string.IsNullOrWhiteSpace(sortBy) ? "created" : sortBy.ToLowerInvariant()) switch
        {
            "created" => descending ? query.OrderByDescending(reservation => reservation.CreatedAt) : query.OrderBy(reservation => reservation.CreatedAt),
            "reference" => descending ? query.OrderByDescending(reservation => reservation.Reference) : query.OrderBy(reservation => reservation.Reference),
            "checkin" => descending ? query.OrderByDescending(reservation => reservation.CheckIn) : query.OrderBy(reservation => reservation.CheckIn),
            "checkout" => descending ? query.OrderByDescending(reservation => reservation.CheckOut) : query.OrderBy(reservation => reservation.CheckOut),
            "status" => descending ? query.OrderByDescending(reservation => reservation.Status) : query.OrderBy(reservation => reservation.Status),
            "total" => descending ? query.OrderByDescending(reservation => reservation.TotalPrice) : query.OrderBy(reservation => reservation.TotalPrice),
            _ => descending ? query.OrderByDescending(reservation => reservation.CreatedAt) : query.OrderBy(reservation => reservation.CreatedAt)
        };

        return ordered.ThenBy(reservation => reservation.Id);
    }

    private IQueryable<Reservation> Query() => db.Reservations
        .AsNoTracking()
        .Include(reservation => reservation.Customer)
        .Include(reservation => reservation.Rooms)
            .ThenInclude(link => link.Room)
                .ThenInclude(room => room.RoomType)
                    .ThenInclude(type => type.Images)
        .Include(reservation => reservation.Payment);

    private async Task<string> GenerateReferenceAsync(CancellationToken ct)
    {
        while (true)
        {
            var reference = $"RN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
            if (!await db.Reservations.AnyAsync(entity => entity.Reference == reference, ct))
                return reference;
        }
    }

    private void EnqueueConfirmationEmail(ReservationDto reservation, string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return;

        var encoder = HtmlEncoder.Default;
        var customerName = encoder.Encode(reservation.CustomerName);
        var reference = encoder.Encode(reservation.Reference);
        var roomNumbers = string.Join(", ", reservation.Rooms.Select(room => encoder.Encode(room.RoomNumber)));
        var body = $"""
            <h2>Reservation confirmed</h2>
            <p>Dear {customerName},</p>
            <p>Your reservation <strong>{reference}</strong> has been created.</p>
            <ul>
                <li>Check-in: {reservation.CheckIn:yyyy-MM-dd}</li>
                <li>Check-out: {reservation.CheckOut:yyyy-MM-dd}</li>
                <li>Rooms: {roomNumbers}</li>
                <li>Total: {reservation.TotalPrice:0.00} MAD</li>
            </ul>
            <p>Thank you for choosing Riad Nova.</p>
            """;

        try
        {
            if (!emailQueue.Enqueue(email, $"Riad Nova - Reservation {reservation.Reference}", body))
                logger.LogWarning("Email queue rejected the confirmation for {Reference}", reservation.Reference);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not enqueue confirmation email for reservation {Reference}", reservation.Reference);
        }
    }
}
