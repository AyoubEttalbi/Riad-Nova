using Microsoft.EntityFrameworkCore;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Domain.Enums;

namespace RiadNova.Application.Services;

public class AlertService(IAppDbContext db) : IAlertService
{
    public async Task<IReadOnlyList<AlertDto>> GetActiveAlertsAsync(CancellationToken ct = default)
    {
        var alerts = new List<AlertDto>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // 1. Check-ins expected today
        var checkInsToday = await db.Reservations.AsNoTracking()
            .Include(r => r.Customer)
            .Where(r => r.CheckIn == today && (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Pending))
            .ToListAsync(ct);

        foreach (var r in checkInsToday)
        {
            alerts.Add(new AlertDto(
                Category: "Arrival",
                Title: $"Check-in expected: {r.Customer.FirstName} {r.Customer.LastName}",
                Message: $"Reservation {r.Reference} is scheduled for check-in today. Status: {r.Status}.",
                Severity: "Info",
                CreatedAt: DateTime.UtcNow,
                Reference: r.Reference));
        }

        // 2. Check-outs expected today
        var checkOutsToday = await db.Reservations.AsNoTracking()
            .Include(r => r.Customer)
            .Where(r => r.CheckOut == today && r.Status == ReservationStatus.CheckedIn)
            .ToListAsync(ct);

        foreach (var r in checkOutsToday)
        {
            alerts.Add(new AlertDto(
                Category: "Departure",
                Title: $"Check-out scheduled: {r.Customer.FirstName} {r.Customer.LastName}",
                Message: $"Reservation {r.Reference} is scheduled for check-out today.",
                Severity: "Info",
                CreatedAt: DateTime.UtcNow,
                Reference: r.Reference));
        }

        // 3. Pending reservations older than 24 hours
        var pendingCutoff = DateTime.UtcNow.AddHours(-24);
        var pendingReservations = await db.Reservations.AsNoTracking()
            .Include(r => r.Customer)
            .Where(r => r.Status == ReservationStatus.Pending && r.CreatedAt <= pendingCutoff)
            .ToListAsync(ct);

        foreach (var r in pendingReservations)
        {
            alerts.Add(new AlertDto(
                Category: "Payment",
                Title: $"Pending reservation awaiting payment: {r.Reference}",
                Message: $"Customer {r.Customer.FirstName} {r.Customer.LastName} booked on {r.CreatedAt:yyyy-MM-dd HH:mm} but payment is not recorded ({r.TotalPrice:0.00} MAD).",
                Severity: "Warning",
                CreatedAt: r.CreatedAt,
                Reference: r.Reference));
        }

        // 4. Rooms in Maintenance
        var maintenanceRooms = await db.Rooms.AsNoTracking()
            .Where(r => r.Status == RoomStatus.Maintenance)
            .ToListAsync(ct);

        foreach (var room in maintenanceRooms)
        {
            alerts.Add(new AlertDto(
                Category: "Room",
                Title: $"Room {room.Number} is under maintenance",
                Message: $"Room {room.Number} (Floor {room.Floor}) is marked under maintenance and unavailable for booking.",
                Severity: "Warning",
                CreatedAt: DateTime.UtcNow,
                Reference: room.Number));
        }

        // 5. Unread system notifications
        var unreadNotifications = await db.Notifications.AsNoTracking()
            .Where(n => !n.IsRead)
            .OrderByDescending(n => n.CreatedAt)
            .Take(10)
            .ToListAsync(ct);

        foreach (var n in unreadNotifications)
        {
            alerts.Add(new AlertDto(
                Category: n.Type.ToString(),
                Title: n.Title,
                Message: n.Message,
                Severity: n.Type == NotificationType.Alert ? "Urgent" : "Info",
                CreatedAt: n.CreatedAt,
                Reference: null));
        }

        return alerts.OrderByDescending(a => a.CreatedAt).ToList();
    }
}
