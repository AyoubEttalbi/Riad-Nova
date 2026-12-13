using Microsoft.EntityFrameworkCore;
using RiadNova.Application.Common.Exceptions;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Application.Mappings;
using RiadNova.Domain.Entities;

namespace RiadNova.Application.Services;

public class RoomTypeService(IAppDbContext db) : IRoomTypeService
{
    public async Task<IReadOnlyList<RoomTypeDto>> GetAllAsync(bool includeInactive = false, CancellationToken ct = default)
    {
        var query = db.RoomTypes.AsNoTracking().Include(type => type.Images).AsQueryable();
        if (!includeInactive)
            query = query.Where(type => type.IsActive);

        var types = await query.OrderBy(type => type.Name).ToListAsync(ct);
        return types.Select(type => type.ToDto()).ToList();
    }

    public async Task<RoomTypeDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var type = await db.RoomTypes.AsNoTracking()
            .Include(roomType => roomType.Images)
            .FirstOrDefaultAsync(roomType => roomType.Id == id, ct)
            ?? throw NotFoundException.For("Room type", id);

        return type.ToDto();
    }

    public async Task<RoomTypeDto> CreateAsync(SaveRoomTypeRequest request, CancellationToken ct = default)
    {
        Validate(request);

        var type = new RoomType
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            BasePrice = request.BasePrice,
            Capacity = request.Capacity,
            IsActive = request.IsActive,
            Images = request.Images
                .Select(image => new RoomImage { Url = image.Url, IsCover = image.IsCover, SortOrder = image.SortOrder })
                .ToList()
        };

        db.RoomTypes.Add(type);
        await db.SaveChangesAsync(ct);
        return type.ToDto();
    }

    public async Task<RoomTypeDto> UpdateAsync(Guid id, SaveRoomTypeRequest request, CancellationToken ct = default)
    {
        Validate(request);

        var type = await db.RoomTypes.Include(roomType => roomType.Images)
            .FirstOrDefaultAsync(roomType => roomType.Id == id, ct)
            ?? throw NotFoundException.For("Room type", id);

        type.Name = request.Name.Trim();
        type.Description = request.Description.Trim();
        type.BasePrice = request.BasePrice;
        type.Capacity = request.Capacity;
        type.IsActive = request.IsActive;

        db.RoomImages.RemoveRange(type.Images);
        var images = request.Images
            .Select(image => new RoomImage
            {
                RoomTypeId = type.Id,
                Url = image.Url,
                IsCover = image.IsCover,
                SortOrder = image.SortOrder
            })
            .ToList();
        db.RoomImages.AddRange(images);
        type.Images = images;

        await db.SaveChangesAsync(ct);
        return type.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var type = await db.RoomTypes.FirstOrDefaultAsync(roomType => roomType.Id == id, ct)
            ?? throw NotFoundException.For("Room type", id);

        if (await db.Rooms.AnyAsync(room => room.RoomTypeId == id, ct))
            throw new BusinessRuleException("Cannot delete a room type that still has rooms.");

        db.RoomTypes.Remove(type);
        await db.SaveChangesAsync(ct);
    }

    private static void Validate(SaveRoomTypeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessRuleException("Room type name is required.");
        if (request.BasePrice < 0)
            throw new BusinessRuleException("Base price cannot be negative.");
        if (request.Capacity <= 0)
            throw new BusinessRuleException("Capacity must be greater than zero.");
    }
}
