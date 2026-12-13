using Microsoft.EntityFrameworkCore;
using RiadNova.Application.Common;
using RiadNova.Application.Common.Exceptions;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Application.Mappings;
using RiadNova.Domain.Entities;
using RiadNova.Domain.Enums;

namespace RiadNova.Application.Services;

public class RoomService(IAppDbContext db) : IRoomService
{
    public async Task<PagedResult<RoomDto>> SearchAsync(RoomFilter filter, CancellationToken ct = default)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize is < 1 or > 100 ? 10 : filter.PageSize;

        var query = db.Rooms.AsNoTracking().Include(room => room.RoomType).AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(room => room.Number.ToLower().Contains(search));
        }

        if (filter.RoomTypeId is not null)
            query = query.Where(room => room.RoomTypeId == filter.RoomTypeId);

        if (filter.Status is not null)
            query = query.Where(room => room.Status == filter.Status);

        var total = await query.CountAsync(ct);
        var rooms = await ApplySort(query, filter.SortBy, filter.SortDescending)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return PagedResult<RoomDto>.Create(rooms.Select(room => room.ToDto()).ToList(), page, pageSize, total);
    }

    public async Task<RoomDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var room = await db.Rooms.AsNoTracking()
            .Include(entity => entity.RoomType)
            .FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Room", id);

        return room.ToDto();
    }

    public async Task<IReadOnlyList<RoomDto>> GetAvailableAsync(
        DateOnly checkIn,
        DateOnly checkOut,
        Guid? roomTypeId = null,
        CancellationToken ct = default)
    {
        if (checkOut <= checkIn)
            throw new BusinessRuleException("Check-out date must be after check-in date.");

        var query = db.Rooms.AsNoTracking()
            .Include(room => room.RoomType)
            .Where(room => room.Status == RoomStatus.Available)
            .Where(room => !room.Reservations.Any(link =>
                link.Reservation.Status != ReservationStatus.Cancelled &&
                link.Reservation.CheckIn < checkOut &&
                link.Reservation.CheckOut > checkIn));

        if (roomTypeId is not null)
            query = query.Where(room => room.RoomTypeId == roomTypeId);

        var rooms = await query.OrderBy(room => room.Number).ThenBy(room => room.Id).ToListAsync(ct);
        return rooms.Select(room => room.ToDto()).ToList();
    }

    public async Task<RoomDto> CreateAsync(SaveRoomRequest request, CancellationToken ct = default)
    {
        Validate(request);

        if (await db.Rooms.AnyAsync(room => room.Number == request.Number.Trim(), ct))
            throw new BusinessRuleException($"Room number '{request.Number}' already exists.");

        var type = await db.RoomTypes.FirstOrDefaultAsync(entity => entity.Id == request.RoomTypeId, ct)
            ?? throw NotFoundException.For("Room type", request.RoomTypeId);

        var room = new Room
        {
            Number = request.Number.Trim(),
            Floor = request.Floor,
            Status = request.Status,
            RoomTypeId = request.RoomTypeId,
            RoomType = type
        };

        db.Rooms.Add(room);
        await db.SaveChangesAsync(ct);
        return room.ToDto();
    }

    public async Task<RoomDto> UpdateAsync(Guid id, SaveRoomRequest request, CancellationToken ct = default)
    {
        Validate(request);

        var room = await db.Rooms.Include(entity => entity.RoomType)
            .FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Room", id);

        if (await db.Rooms.AnyAsync(entity => entity.Number == request.Number.Trim() && entity.Id != id, ct))
            throw new BusinessRuleException($"Room number '{request.Number}' already exists.");

        room.Number = request.Number.Trim();
        room.Floor = request.Floor;
        room.Status = request.Status;
        room.RoomTypeId = request.RoomTypeId;

        await db.SaveChangesAsync(ct);

        var type = await db.RoomTypes.AsNoTracking().FirstAsync(entity => entity.Id == request.RoomTypeId, ct);
        room.RoomType = type;
        return room.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var room = await db.Rooms.FirstOrDefaultAsync(entity => entity.Id == id, ct)
            ?? throw NotFoundException.For("Room", id);

        if (await db.ReservationRooms.AnyAsync(link => link.RoomId == id, ct))
            throw new BusinessRuleException("Cannot delete a room that is referenced by reservations.");

        db.Rooms.Remove(room);
        await db.SaveChangesAsync(ct);
    }

    private static IQueryable<Room> ApplySort(IQueryable<Room> query, string? sortBy, bool descending)
    {
        var ordered = sortBy?.ToLowerInvariant() switch
        {
            "floor" => descending ? query.OrderByDescending(room => room.Floor) : query.OrderBy(room => room.Floor),
            "status" => descending ? query.OrderByDescending(room => room.Status) : query.OrderBy(room => room.Status),
            "type" => descending ? query.OrderByDescending(room => room.RoomType.Name) : query.OrderBy(room => room.RoomType.Name),
            "price" => descending ? query.OrderByDescending(room => room.RoomType.BasePrice) : query.OrderBy(room => room.RoomType.BasePrice),
            "created" => descending ? query.OrderByDescending(room => room.CreatedAt) : query.OrderBy(room => room.CreatedAt),
            _ => descending ? query.OrderByDescending(room => room.Number) : query.OrderBy(room => room.Number)
        };

        return ordered.ThenBy(room => room.Id);
    }

    private static void Validate(SaveRoomRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Number))
            throw new BusinessRuleException("Room number is required.");
        if (request.Floor < 0)
            throw new BusinessRuleException("Floor cannot be negative.");
    }
}
