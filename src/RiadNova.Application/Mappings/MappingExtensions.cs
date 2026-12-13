using RiadNova.Application.DTOs;
using RiadNova.Domain.Entities;

namespace RiadNova.Application.Mappings;

public static class MappingExtensions
{
    public static RoomDto ToDto(this Room room) => new(
        room.Id,
        room.Number,
        room.Floor,
        room.Status,
        room.RoomTypeId,
        room.RoomType?.Name ?? string.Empty,
        room.RoomType?.BasePrice ?? 0,
        room.RoomType?.Capacity ?? 0);

    public static RoomTypeDto ToDto(this RoomType roomType) => new(
        roomType.Id,
        roomType.Name,
        roomType.Description,
        roomType.BasePrice,
        roomType.Capacity,
        roomType.IsActive,
        roomType.Images.OrderBy(image => image.SortOrder).Select(image => image.Url).ToList());

    public static CustomerDto ToDto(this Customer customer, int reservationCount = 0) => new(
        customer.Id,
        customer.FirstName,
        customer.LastName,
        customer.Email,
        customer.Phone,
        customer.CreatedAt,
        reservationCount);

    public static EmployeeDto ToDto(this Employee employee) => new(
        employee.Id,
        employee.FirstName,
        employee.LastName,
        employee.Email,
        employee.Position,
        employee.HireDate,
        employee.IsActive);

    public static PaymentDto ToDto(this Payment payment) => new(
        payment.Id,
        payment.ReservationId,
        payment.Reservation?.Reference ?? string.Empty,
        payment.Amount,
        payment.Method,
        payment.Status,
        payment.TransactionReference,
        payment.PaidAt);

    public static ReservationDto ToDto(this Reservation reservation) => new(
        reservation.Id,
        reservation.Reference,
        reservation.CustomerId,
        reservation.Customer?.FullName ?? string.Empty,
        reservation.CheckIn,
        reservation.CheckOut,
        reservation.Status,
        reservation.TotalPrice,
        reservation.Notes,
        reservation.CreatedAt,
        reservation.Rooms
            .Select(room => new ReservationRoomDto(
                room.RoomId,
                room.Room?.Number ?? string.Empty,
                room.PricePerNight,
                room.Room?.RoomType?.Images.OrderBy(image => image.SortOrder).FirstOrDefault()?.Url))
            .ToList(),
        reservation.Payment?.ToDto());
}
