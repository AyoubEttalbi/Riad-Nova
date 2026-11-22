using Microsoft.EntityFrameworkCore;
using RiadNova.Application.Common.Exceptions;
using RiadNova.Application.DTOs;
using RiadNova.Application.Services;
using RiadNova.Domain.Entities;
using RiadNova.Domain.Enums;
using RiadNova.Infrastructure.Persistence;

namespace RiadNova.UnitTests;

public class PaymentServiceTests
{
    [Fact]
    public async Task CreateAsync_WhenAmountEqualsReservationTotal_ConfirmsPendingReservation()
    {
        await using var db = CreateDb();
        var (reservation, _) = SeedReservation(db, total: 900m);
        var service = new PaymentService(db);

        var payment = await service.CreateAsync(new CreatePaymentRequest(reservation.Id, 900m, PaymentMethod.CreditCard, "TX-CONFIRM"));

        Assert.Equal(PaymentStatus.Paid, payment.Status);
        var dbReservation = await db.Reservations.SingleAsync(r => r.Id == reservation.Id);
        Assert.Equal(ReservationStatus.Confirmed, dbReservation.Status);
    }

    [Fact]
    public async Task CreateAsync_WhenAmountDiffersFromTotal_Throws()
    {
        await using var db = CreateDb();
        var (reservation, _) = SeedReservation(db, total: 1000m);
        var service = new PaymentService(db);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(new CreatePaymentRequest(reservation.Id, 500m, PaymentMethod.Cash)));
    }

    [Fact]
    public async Task CreateAsync_WhenReservationAlreadyPaid_Throws()
    {
        await using var db = CreateDb();
        var (reservation, _) = SeedReservation(db, total: 600m);
        var service = new PaymentService(db);

        await service.CreateAsync(new CreatePaymentRequest(reservation.Id, 600m, PaymentMethod.CreditCard));

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(new CreatePaymentRequest(reservation.Id, 600m, PaymentMethod.Cash)));
    }

    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static (Reservation, Customer) SeedReservation(AppDbContext db, decimal total)
    {
        var customer = new Customer { FirstName = "Payment", LastName = "User", Email = $"{Guid.NewGuid():N}@test.ma", Phone = "0612345678" };
        var type = new RoomType { Name = "Deluxe", Description = "Test", BasePrice = total, Capacity = 2 };
        var room = new Room { Number = "201", Floor = 2, RoomType = type, Status = RoomStatus.Available };

        var reservation = new Reservation
        {
            Reference = $"RN-{DateTime.UtcNow:yyyyMMdd}-TEST01",
            Customer = customer,
            CheckIn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            CheckOut = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2),
            Status = ReservationStatus.Pending,
            TotalPrice = total,
            Rooms = [new ReservationRoom { Room = room, PricePerNight = total }]
        };

        db.Customers.Add(customer);
        db.Rooms.Add(room);
        db.Reservations.Add(reservation);
        db.SaveChanges();

        return (reservation, customer);
    }
}
