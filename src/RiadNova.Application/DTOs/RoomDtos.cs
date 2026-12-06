using RiadNova.Domain.Enums;

namespace RiadNova.Application.DTOs;

public record RoomDto(
    Guid Id,
    string Number,
    int Floor,
    RoomStatus Status,
    Guid RoomTypeId,
    string RoomTypeName,
    decimal BasePrice,
    int Capacity);

public record RoomTypeDto(
    Guid Id,
    string Name,
    string Description,
    decimal BasePrice,
    int Capacity,
    bool IsActive,
    IReadOnlyList<string> Images);

public record RoomImageRequest(string Url, bool IsCover, int SortOrder);

public record SaveRoomTypeRequest(
    string Name,
    string Description,
    decimal BasePrice,
    int Capacity,
    bool IsActive,
    IReadOnlyList<RoomImageRequest> Images);

public record SaveRoomRequest(string Number, int Floor, Guid RoomTypeId, RoomStatus Status);

public record RoomFilter(
    string? Search = null,
    Guid? RoomTypeId = null,
    RoomStatus? Status = null,
    int Page = 1,
    int PageSize = 10,
    string? SortBy = null,
    bool SortDescending = false);
