using Microsoft.EntityFrameworkCore;
using RiadNova.Application.Common;
using RiadNova.Application.Common.Exceptions;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Application.Mappings;
using RiadNova.Domain.Entities;
using RiadNova.Domain.Enums;

namespace RiadNova.Application.Services;

public class PaymentService(IAppDbContext db) : IPaymentService
{
    public async Task<PagedResult<PaymentDto>> SearchAsync(PaymentFilter filter, CancellationToken ct = default)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize is < 1 or > 100 ? 10 : filter.PageSize;

        var query = db.Payments.AsNoTracking()
            .Include(payment => payment.Reservation)
            .AsQueryable();

        if (filter.Status is not null)
            query = query.Where(payment => payment.Status == filter.Status);

        var total = await query.CountAsync(ct);
        var payments = await query
            .OrderByDescending(payment => payment.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return PagedResult<PaymentDto>.Create(
            payments.Select(payment => payment.ToDto()).ToList(),
            page,
            pageSize,
            total);
    }

    public async Task<PaymentDto?> GetByReservationAsync(Guid reservationId, CancellationToken ct = default)
    {
        var payment = await db.Payments.AsNoTracking()
            .Include(entity => entity.Reservation)
            .FirstOrDefaultAsync(entity => entity.ReservationId == reservationId, ct);

        return payment?.ToDto();
    }

    public async Task<PaymentDto> CreateAsync(CreatePaymentRequest request, CancellationToken ct = default)
    {
        if (request.Amount <= 0)
            throw new BusinessRuleException("Payment amount must be greater than zero.");

        var reservation = await db.Reservations
            .Include(entity => entity.Payment)
            .FirstOrDefaultAsync(entity => entity.Id == request.ReservationId, ct)
            ?? throw NotFoundException.For("Reservation", request.ReservationId);

        if (reservation.Status is ReservationStatus.Cancelled or ReservationStatus.CheckedIn or ReservationStatus.CheckedOut)
            throw new BusinessRuleException($"Cannot pay for a reservation in {reservation.Status} status.");
        if (reservation.Payment is { Status: PaymentStatus.Paid })
            throw new BusinessRuleException("This reservation is already paid.");
        if (request.Amount != reservation.TotalPrice)
            throw new BusinessRuleException($"Payment amount must equal the reservation total ({reservation.TotalPrice:0.00}).");

        var payment = new Payment
        {
            ReservationId = reservation.Id,
            Amount = request.Amount,
            Method = request.Method,
            Status = PaymentStatus.Paid,
            TransactionReference = request.TransactionReference,
            PaidAt = DateTime.UtcNow
        };

        db.Payments.Add(payment);
        reservation.Payment = payment;

        if (reservation.Status == ReservationStatus.Pending)
            reservation.Status = ReservationStatus.Confirmed;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new BusinessRuleException("This reservation is already paid.");
        }

        payment.Reservation = reservation;
        return payment.ToDto();
    }
}
