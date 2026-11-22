using Microsoft.EntityFrameworkCore;
using RiadNova.Application.Services;
using RiadNova.Domain.Entities;
using RiadNova.Domain.Enums;
using RiadNova.Infrastructure.Persistence;

namespace RiadNova.UnitTests;

public class AlertServiceTests
{
    [Fact]
    public async Task GetActiveAlertsAsync_DetectsMaintenanceRoomsAndTodayArrivals()
    {
        await using var db = CreateDb();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var customer = new Customer { FirstName = "Salma", LastName = "Bennani", Email = "salma@test.ma", Phone = "0600000001" };
        var type = new RoomType { Name = "Suite", Description = "Luxury", BasePrice = 1200m, Capacity = 2 };
        var roomMaint = new Room { Number = "305", Floor = 3, RoomType = type, Status = RoomStatus.Maintenance };
        var roomNormal = new Room { Number = "102", Floor = 1, RoomType = type, Status = RoomStatus.Available };

        var reservationToday = new Reservation
        {
            Reference = "RN-TODAY-001",
            Customer = customer,
            CheckIn = today,
            CheckOut = today.AddDays(2),
            Status = ReservationStatus.Confirmed,
            TotalPrice = 2400m
        };

        db.Customers.Add(customer);
        db.Rooms.AddRange(roomMaint, roomNormal);
        db.Reservations.Add(reservationToday);
        await db.SaveChangesAsync();

        var service = new AlertService(db);
        var alerts = await service.GetActiveAlertsAsync();

        Assert.Contains(alerts, a => a.Category == "Arrival" && a.Reference == "RN-TODAY-001");
        Assert.Contains(alerts, a => a.Category == "Room" && a.Reference == "305");
    }

    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }
}
