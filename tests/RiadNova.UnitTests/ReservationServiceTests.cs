using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using RiadNova.Application.Common.Exceptions;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Application.Services;
using RiadNova.Domain.Entities;
using RiadNova.Domain.Enums;
using RiadNova.Infrastructure.Persistence;

namespace RiadNova.UnitTests;

public class ReservationServiceTests
{
    [Fact]
    public async Task CreateAsync_ComputesTotalPriceFromNightsAndRoomPrice()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db, price: 500m);
        var service = CreateService(db);

        var reservation = await service.CreateAsync(new CreateReservationRequest(
            customer.Id,
            CheckIn,
            CheckIn.AddDays(2),
            [room.Id]));

        Assert.Equal(1000m, reservation.TotalPrice);
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Single(reservation.Rooms);
    }

    [Fact]
    public async Task CreateAsync_WhenRoomAlreadyBookedForOverlappingDates_Throws()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db);
        var service = CreateService(db);

        await service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn, CheckIn.AddDays(3), [room.Id]));

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn.AddDays(2), CheckIn.AddDays(5), [room.Id])));

        Assert.Contains(room.Number, exception.Message);
    }

    [Fact]
    public async Task CreateAsync_WhenDatesDoNotOverlap_Succeeds()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db);
        var service = CreateService(db);

        await service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn, CheckIn.AddDays(2), [room.Id]));

        var second = await service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn.AddDays(2), CheckIn.AddDays(4), [room.Id]));

        Assert.NotNull(second.Reference);
    }

    [Fact]
    public async Task CreateAsync_WhenExistingReservationIsCancelled_Succeeds()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db);
        var service = CreateService(db);

        var first = await service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn, CheckIn.AddDays(2), [room.Id]));
        await service.CancelAsync(first.Id);

        var second = await service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn, CheckIn.AddDays(2), [room.Id]));

        Assert.Equal(ReservationStatus.Pending, second.Status);
    }

    [Fact]
    public async Task CreateAsync_EnqueuesConfirmationEmailOnce()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db);
        var queue = new RecordingEmailQueue();
        var service = new ReservationService(db, queue, NullLogger<ReservationService>.Instance);

        var reservation = await service.CreateAsync(new CreateReservationRequest(
            customer.Id, CheckIn, CheckIn.AddDays(1), [room.Id]));

        Assert.Single(queue.Messages);
        Assert.Equal(customer.Email, queue.Messages[0].To);
        Assert.Contains(reservation.Reference, queue.Messages[0].Subject, StringComparison.Ordinal);
        Assert.Contains(reservation.Reference, queue.Messages[0].Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateAsync_WhenQueueRejects_DoesNotFailReservation()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db);
        var service = new ReservationService(db, new RejectingEmailQueue(), NullLogger<ReservationService>.Instance);

        var reservation = await service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn, CheckIn.AddDays(1), [room.Id]));

        Assert.NotEqual(Guid.Empty, reservation.Id);
    }

    [Fact]
    public async Task CreateAsync_WhenCheckOutIsBeforeCheckIn_Throws()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db);
        var service = CreateService(db);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn, CheckIn, [room.Id])));
    }

    [Fact]
    public async Task CancelAsync_WhenPaid_MarksPaymentAsRefunded()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db, price: 400m);
        var service = CreateService(db);
        var paymentService = new PaymentService(db);

        var reservation = await service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn, CheckIn.AddDays(2), [room.Id]));
        await paymentService.CreateAsync(new CreatePaymentRequest(reservation.Id, 800m, PaymentMethod.CreditCard, "TX-12345"));

        await service.CancelAsync(reservation.Id);

        var dbPayment = await db.Payments.SingleAsync(p => p.ReservationId == reservation.Id);
        Assert.Equal(PaymentStatus.Refunded, dbPayment.Status);

        var dbReservation = await db.Reservations.SingleAsync(r => r.Id == reservation.Id);
        Assert.Equal(ReservationStatus.Cancelled, dbReservation.Status);
    }

    [Fact]
    public async Task UpdateStatusAsync_CheckedIn_MarksRoomsOccupied()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db);
        var service = CreateService(db);
        var reservation = await service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn, CheckIn.AddDays(1), [room.Id]));
        db.Payments.Add(new Payment
        {
            ReservationId = reservation.Id,
            Amount = reservation.TotalPrice,
            Method = PaymentMethod.Cash,
            Status = PaymentStatus.Paid,
            PaidAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        await service.UpdateStatusAsync(reservation.Id, ReservationStatus.CheckedIn);

        var dbRoom = await db.Rooms.SingleAsync(entity => entity.Id == room.Id);
        Assert.Equal(RoomStatus.Occupied, dbRoom.Status);
    }

    [Fact]
    public async Task UpdateStatusAsync_CheckedIn_WhenUnpaid_Throws()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db);
        var service = CreateService(db);
        var reservation = await service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn, CheckIn.AddDays(1), [room.Id]));

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.UpdateStatusAsync(reservation.Id, ReservationStatus.CheckedIn));
    }

    [Fact]
    public async Task CancelAsync_WhenCheckedIn_Throws()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db);
        var service = CreateService(db);
        var reservation = await service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn, CheckIn.AddDays(1), [room.Id]));
        db.Payments.Add(new Payment
        {
            ReservationId = reservation.Id,
            Amount = reservation.TotalPrice,
            Method = PaymentMethod.Cash,
            Status = PaymentStatus.Paid,
            PaidAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        await service.UpdateStatusAsync(reservation.Id, ReservationStatus.CheckedIn);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CancelAsync(reservation.Id));
    }

    [Fact]
    public async Task UpdateStatusAsync_Cancelled_RefundsAndReleasesRooms()
    {
        await using var db = CreateDb();
        var (customer, room) = Seed(db);
        var service = CreateService(db);
        var reservation = await service.CreateAsync(new CreateReservationRequest(customer.Id, CheckIn, CheckIn.AddDays(1), [room.Id]));
        db.Payments.Add(new Payment
        {
            ReservationId = reservation.Id,
            Amount = reservation.TotalPrice,
            Method = PaymentMethod.CreditCard,
            Status = PaymentStatus.Paid,
            PaidAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        await service.UpdateStatusAsync(reservation.Id, ReservationStatus.Cancelled);

        var payment = await db.Payments.SingleAsync();
        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        var dbRoom = await db.Rooms.SingleAsync(entity => entity.Id == room.Id);
        Assert.Equal(RoomStatus.Available, dbRoom.Status);
    }

    private static DateOnly CheckIn => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static (Customer, Room) Seed(AppDbContext db, decimal price = 450m)
    {
        var type = new RoomType { Name = "Single", Description = "Test", BasePrice = price, Capacity = 1 };
        var room = new Room { Number = "101", Floor = 1, RoomType = type, Status = RoomStatus.Available };
        var customer = new Customer { FirstName = "Test", LastName = "User", Email = $"{Guid.NewGuid():N}@test.ma", Phone = "0600000000" };

        db.Customers.Add(customer);
        db.Rooms.Add(room);
        db.SaveChanges();

        return (customer, room);
    }

    private static ReservationService CreateService(AppDbContext db)
        => new(db, new RecordingEmailQueue(), NullLogger<ReservationService>.Instance);

    private sealed class RecordingEmailQueue : IEmailQueue
    {
        public List<(string To, string Subject, string Body)> Messages { get; } = [];

        public bool Enqueue(string to, string subject, string htmlBody)
        {
            Messages.Add((to, subject, htmlBody));
            return true;
        }
    }

    private sealed class RejectingEmailQueue : IEmailQueue
    {
        public bool Enqueue(string to, string subject, string htmlBody) => false;
    }
}
