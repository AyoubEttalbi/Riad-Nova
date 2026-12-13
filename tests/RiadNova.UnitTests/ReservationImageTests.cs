using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using RiadNova.Application.Interfaces;
using RiadNova.Application.Services;
using RiadNova.Domain.Entities;
using RiadNova.Domain.Enums;
using RiadNova.Infrastructure.Persistence;

namespace RiadNova.UnitTests;

public class ReservationImageTests
{
    [Fact]
    public async Task GetByIdAsync_UsesLowestSortOrderImageAsCover()
    {
        await using var db = CreateDb();
        var reservation = Seed(db, [
            new RoomImage { Url = "/second.jpg", SortOrder = 2 },
            new RoomImage { Url = "/first.jpg", SortOrder = 0 },
            new RoomImage { Url = "/middle.jpg", SortOrder = 1 }
        ]);
        var service = CreateService(db);

        var dto = await service.GetByIdAsync(reservation.Id);

        Assert.Equal("/first.jpg", dto.Rooms.Single().ImageUrl);
    }

    [Fact]
    public async Task GetByIdAsync_WhenRoomTypeHasNoImages_ReturnsNullImageUrl()
    {
        await using var db = CreateDb();
        var reservation = Seed(db, []);
        var service = CreateService(db);

        var dto = await service.GetByIdAsync(reservation.Id);

        Assert.Null(dto.Rooms.Single().ImageUrl);
    }

    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static Reservation Seed(AppDbContext db, IReadOnlyList<RoomImage> images)
    {
        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        var type = new RoomType { Name = "Single", Description = "Test", BasePrice = 500m, Capacity = 1, Images = images.ToList() };
        var room = new Room { Number = "101", Floor = 1, RoomType = type, Status = RoomStatus.Available };
        var customer = new Customer { FirstName = "Test", LastName = "User", Email = $"{Guid.NewGuid():N}@test.ma" };
        var reservation = new Reservation
        {
            Reference = "RN-TEST",
            Customer = customer,
            CheckIn = checkIn,
            CheckOut = checkIn.AddDays(2),
            TotalPrice = 1000m,
            Rooms = [new ReservationRoom { Room = room, PricePerNight = 500m }]
        };

        db.Reservations.Add(reservation);
        db.SaveChanges();
        return reservation;
    }

    private static ReservationService CreateService(AppDbContext db)
        => new(db, new NoopEmailQueue(), NullLogger<ReservationService>.Instance);

    private sealed class NoopEmailQueue : IEmailQueue
    {
        public bool Enqueue(string to, string subject, string htmlBody) => true;
    }
}
