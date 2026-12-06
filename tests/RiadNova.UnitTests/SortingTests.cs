using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Application.Services;
using RiadNova.Domain.Entities;
using RiadNova.Infrastructure.Persistence;

namespace RiadNova.UnitTests;

public class SortingTests
{
    [Fact]
    public async Task RoomService_SortsByPriceDescending()
    {
        await using var db = CreateDb();
        var cheap = new RoomType { Name = "Cheap", BasePrice = 100m, Capacity = 1 };
        var mid = new RoomType { Name = "Mid", BasePrice = 200m, Capacity = 2 };
        var dear = new RoomType { Name = "Dear", BasePrice = 300m, Capacity = 3 };
        db.Rooms.AddRange(
            new Room { Number = "101", RoomType = cheap },
            new Room { Number = "102", RoomType = mid },
            new Room { Number = "103", RoomType = dear });
        await db.SaveChangesAsync();

        var result = await new RoomService(db).SearchAsync(new RoomFilter(SortBy: "price", SortDescending: true));

        Assert.Equal(["103", "102", "101"], result.Items.Select(room => room.Number));
    }

    [Fact]
    public async Task CustomerService_SortsByEmailAscending()
    {
        await using var db = CreateDb();
        db.Customers.AddRange(
            new Customer { FirstName = "Zoe", LastName = "Z", Email = "zoe@test.ma", Phone = "1" },
            new Customer { FirstName = "Ali", LastName = "A", Email = "ali@test.ma", Phone = "2" },
            new Customer { FirstName = "Mia", LastName = "M", Email = "mia@test.ma", Phone = "3" });
        await db.SaveChangesAsync();

        var result = await new CustomerService(db).SearchAsync(new CustomerFilter(SortBy: "email"));

        Assert.Equal(["ali@test.ma", "mia@test.ma", "zoe@test.ma"], result.Items.Select(customer => customer.Email));
    }

    [Fact]
    public async Task RoomService_SortDirectionIsHonored()
    {
        await using var db = CreateDb();
        var cheap = new RoomType { Name = "Cheap", BasePrice = 100m, Capacity = 1 };
        var dear = new RoomType { Name = "Dear", BasePrice = 300m, Capacity = 1 };
        db.Rooms.AddRange(
            new Room { Number = "101", RoomType = cheap },
            new Room { Number = "102", RoomType = dear });
        await db.SaveChangesAsync();

        var service = new RoomService(db);
        var ascending = await service.SearchAsync(new RoomFilter(SortBy: "price", SortDescending: false));
        var descending = await service.SearchAsync(new RoomFilter(SortBy: "price", SortDescending: true));

        Assert.Equal("101", ascending.Items.First().Number);
        Assert.Equal("102", descending.Items.First().Number);
    }

    [Fact]
    public async Task ReservationService_CreatedAscendingIsHonored()
    {
        await using var db = CreateDb();
        var customer = new Customer { FirstName = "A", LastName = "B", Email = "a@b.ma", Phone = "1" };
        var type = new RoomType { Name = "Single", BasePrice = 100m, Capacity = 1 };
        var room = new Room { Number = "101", RoomType = type };
        db.Customers.Add(customer);
        db.Rooms.Add(room);
        await db.SaveChangesAsync();

        var service = new ReservationService(db, new RecordingEmailQueue(), NullLogger<ReservationService>.Instance);
        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        var older = await service.CreateAsync(new RiadNova.Application.DTOs.CreateReservationRequest(
            customer.Id, checkIn, checkIn.AddDays(1), [room.Id]));
        var newer = await service.CreateAsync(new RiadNova.Application.DTOs.CreateReservationRequest(
            customer.Id, checkIn.AddDays(2), checkIn.AddDays(3), [room.Id]));

        var olderEntity = await db.Reservations.SingleAsync(reservation => reservation.Id == older.Id);
        olderEntity.CreatedAt = DateTime.UtcNow.AddDays(-2);
        await db.SaveChangesAsync();

        var ascending = await service.SearchAsync(new RiadNova.Application.DTOs.ReservationFilter(SortBy: "created", SortDescending: false));
        var descending = await service.SearchAsync(new RiadNova.Application.DTOs.ReservationFilter(SortBy: "created", SortDescending: true));

        Assert.Equal(older.Id, ascending.Items.First().Id);
        Assert.Equal(newer.Id, descending.Items.First().Id);
    }

    [Fact]
    public async Task EmployeeService_SortsByPosition()
    {
        await using var db = CreateDb();
        db.Employees.AddRange(
            new Employee { FirstName = "Z", LastName = "Z", Email = "z@t.ma", Position = "Receptionist", HireDate = new DateOnly(2024, 1, 1) },
            new Employee { FirstName = "A", LastName = "A", Email = "a@t.ma", Position = "Manager", HireDate = new DateOnly(2023, 1, 1) });
        await db.SaveChangesAsync();

        var result = await new EmployeeService(db).SearchAsync(new EmployeeFilter(SortBy: "position"));

        Assert.Equal("Manager", result.Items.First().Position);
    }

    [Fact]
    public async Task RoomService_UnknownSortKey_FallsBackWithoutFailure()
    {
        await using var db = CreateDb();
        var type = new RoomType { Name = "Single", BasePrice = 100m, Capacity = 1 };
        db.Rooms.Add(new Room { Number = "101", RoomType = type });
        await db.SaveChangesAsync();

        var result = await new RoomService(db).SearchAsync(new RoomFilter(SortBy: "bogus"));

        Assert.Single(result.Items);
    }

    private sealed class RecordingEmailQueue : IEmailQueue
    {
        public List<(string To, string Subject, string Body)> Messages { get; } = [];

        public bool Enqueue(string to, string subject, string htmlBody)
        {
            Messages.Add((to, subject, htmlBody));
            return true;
        }
    }

    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }
}
