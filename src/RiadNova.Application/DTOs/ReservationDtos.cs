using RiadNova.Domain.Enums;

namespace RiadNova.Application.DTOs;

public record ReservationRoomDto(Guid RoomId, string RoomNumber, decimal PricePerNight, string? ImageUrl = null);

public record ReservationDto(
    Guid Id,
    string Reference,
    Guid CustomerId,
    string CustomerName,
    DateOnly CheckIn,
    DateOnly CheckOut,
    ReservationStatus Status,
    decimal TotalPrice,
    string? Notes,
    DateTime CreatedAt,
    IReadOnlyList<ReservationRoomDto> Rooms,
    PaymentDto? Payment);

public record CreateReservationRequest(
    Guid? CustomerId,
    DateOnly CheckIn,
    DateOnly CheckOut,
    IReadOnlyList<Guid> RoomIds,
    string? Notes = null);

public record ReservationFilter(
    string? Search = null,
    ReservationStatus? Status = null,
    DateOnly? From = null,
    DateOnly? To = null,
    Guid? CustomerId = null,
    int Page = 1,
    int PageSize = 10,
    string? SortBy = null,
    bool SortDescending = false);
