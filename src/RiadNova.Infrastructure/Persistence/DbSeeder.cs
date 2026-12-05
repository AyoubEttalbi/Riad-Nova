using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RiadNova.Application.Common;
using RiadNova.Domain.Entities;
using RiadNova.Domain.Enums;
using RiadNova.Infrastructure.Identity;

namespace RiadNova.Infrastructure.Persistence;

public static class DbSeeder
{
    public const string AdminEmail = "admin@riadnova.ma";
    public const string AdminPassword = "Admin@123";
    public const string ReceptionEmail = "reception@riadnova.ma";
    public const string ReceptionPassword = "Reception@123";
    public const string CustomerEmail = "customer@riadnova.ma";
    public const string CustomerPassword = "Customer@123";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        var db = provider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in UserRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var admin = await EnsureUserAsync(userManager, AdminEmail, AdminPassword, "Admin Riad Nova", UserRoles.Admin);
        await EnsureUserAsync(userManager, ReceptionEmail, ReceptionPassword, "Reception Desk", UserRoles.Receptionist);
        var customerUser = await EnsureUserAsync(userManager, CustomerEmail, CustomerPassword, "Demo Customer", UserRoles.Customer);

        if (!await db.Employees.AnyAsync())
        {
            db.Employees.Add(new Employee
            {
                FirstName = "Admin",
                LastName = "RiadNova",
                Email = AdminEmail,
                Position = "General Manager",
                HireDate = new DateOnly(2024, 1, 15),
                IdentityUserId = admin.Id
            });
            db.Employees.Add(new Employee
            {
                FirstName = "Reception",
                LastName = "Desk",
                Email = ReceptionEmail,
                Position = "Receptionist",
                HireDate = new DateOnly(2024, 3, 1),
                IdentityUserId = (await userManager.FindByEmailAsync(ReceptionEmail))?.Id
            });
        }

        if (!await db.Customers.AnyAsync())
        {
            db.Customers.Add(new Customer
            {
                FirstName = "Demo",
                LastName = "Customer",
                Email = CustomerEmail,
                Phone = "+212600000000",
                IdentityUserId = customerUser.Id
            });
        }

        if (!await db.RoomTypes.AnyAsync())
        {
            db.RoomTypes.AddRange(
                NewRoomType(
                    "Single",
                    "Cozy single room with a double bed and a private bathroom. Ideal for solo travellers.",
                    450m,
                    1,
                    ["single-1", "single-2"]),
                NewRoomType(
                    "Double",
                    "Spacious double room with a king size bed, seating area and garden view.",
                    750m,
                    2,
                    ["double-1", "double-2"]),
                NewRoomType(
                    "Family",
                    "Large family room with two bedrooms, a lounge and a private terrace.",
                    1200m,
                    4,
                    ["family-1", "family-2"]),
                NewRoomType(
                    "Suite",
                    "Luxury suite with a separate living room, jacuzzi and panoramic terrace view.",
                    1800m,
                    3,
                    ["suite-1", "suite-2"]));
        }

        await db.SaveChangesAsync();

        if (!await db.Rooms.AnyAsync())
        {
            var types = await db.RoomTypes.OrderBy(type => type.Name).ToListAsync();
            var single = types.First(type => type.Name == "Single");
            var doubleRoom = types.First(type => type.Name == "Double");
            var family = types.First(type => type.Name == "Family");
            var suite = types.First(type => type.Name == "Suite");

            var rooms = new List<Room>();
            rooms.AddRange(Enumerable.Range(1, 4).Select(index => new Room
            {
                Number = $"10{index}",
                Floor = 1,
                RoomTypeId = single.Id,
                Status = RoomStatus.Available
            }));
            rooms.AddRange(Enumerable.Range(1, 4).Select(index => new Room
            {
                Number = $"20{index}",
                Floor = 2,
                RoomTypeId = doubleRoom.Id,
                Status = RoomStatus.Available
            }));
            rooms.AddRange(Enumerable.Range(1, 2).Select(index => new Room
            {
                Number = $"30{index}",
                Floor = 3,
                RoomTypeId = family.Id,
                Status = RoomStatus.Available
            }));
            rooms.AddRange(Enumerable.Range(1, 2).Select(index => new Room
            {
                Number = $"40{index}",
                Floor = 4,
                RoomTypeId = suite.Id,
                Status = RoomStatus.Available
            }));

            db.Rooms.AddRange(rooms);
            await db.SaveChangesAsync();
        }

        var placeholders = await db.RoomImages
            .Where(image => image.Url.Contains("picsum.photos"))
            .ToListAsync();
        foreach (var image in placeholders)
        {
            var seed = image.Url.Split('/')[4].Replace("riadnova-", string.Empty);
            image.Url = LocalImage(seed);
        }
        if (placeholders.Count > 0)
            await db.SaveChangesAsync();

        logger.LogInformation("Database seeded successfully.");
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Could not create user '{email}': {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        return user;
    }

    private static string LocalImage(string seed) => seed switch
    {
        "single-1" => "/img/room/room-1.jpg",
        "single-2" => "/img/room/room-b1.jpg",
        "double-1" => "/img/room/room-2.jpg",
        "double-2" => "/img/room/room-b2.jpg",
        "family-1" => "/img/room/room-3.jpg",
        "family-2" => "/img/room/room-b3.jpg",
        "suite-1" => "/img/room/room-4.jpg",
        "suite-2" => "/img/room/room-b4.jpg",
        _ => "/img/room/room-details.jpg"
    };

    private static RoomType NewRoomType(
        string name,
        string description,
        decimal price,
        int capacity,
        string[] imageSeeds) => new()
    {
        Name = name,
        Description = description,
        BasePrice = price,
        Capacity = capacity,
        Images = imageSeeds.Select((seed, index) => new RoomImage
        {
            Url = LocalImage(seed),
            IsCover = index == 0,
            SortOrder = index
        }).ToList()
    };
}
