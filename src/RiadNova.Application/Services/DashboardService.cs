using Microsoft.EntityFrameworkCore;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Application.Mappings;
using RiadNova.Domain.Enums;

namespace RiadNova.Application.Services;

public class DashboardService(IAppDbContext db) : IDashboardService
{
    public async Task<DashboardStatsDto> GetStatsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var totalRooms = await db.Rooms.CountAsync(ct);
        var availableRooms = await db.Rooms.CountAsync(room => room.Status == RoomStatus.Available, ct);
        var occupiedRooms = await db.Rooms.CountAsync(room => room.Status == RoomStatus.Occupied, ct);
        var totalCustomers = await db.Customers.CountAsync(ct);
        var totalReservations = await db.Reservations.CountAsync(ct);
        var pendingReservations = await db.Reservations.CountAsync(
            reservation => reservation.Status == ReservationStatus.Pending, ct);

        var revenue = await db.Payments
            .Where(payment => payment.Status == PaymentStatus.Paid && payment.PaidAt >= monthStart)
            .SumAsync(payment => (decimal?)payment.Amount, ct) ?? 0m;

        var recent = await db.Reservations
            .AsNoTracking()
            .Include(reservation => reservation.Customer)
            .Include(reservation => reservation.Rooms)
                .ThenInclude(link => link.Room)
            .Include(reservation => reservation.Payment)
            .OrderByDescending(reservation => reservation.CreatedAt)
            .Take(5)
            .ToListAsync(ct);

        return new DashboardStatsDto(
            totalRooms,
            availableRooms,
            occupiedRooms,
            totalCustomers,
            totalReservations,
            pendingReservations,
            revenue,
            recent.Select(reservation => reservation.ToDto()).ToList());
    }
}
