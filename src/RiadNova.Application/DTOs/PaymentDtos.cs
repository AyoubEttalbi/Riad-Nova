using RiadNova.Domain.Enums;

namespace RiadNova.Application.DTOs;

public record PaymentDto(
    Guid Id,
    Guid ReservationId,
    string ReservationReference,
    decimal Amount,
    PaymentMethod Method,
    PaymentStatus Status,
    string? TransactionReference,
    DateTime? PaidAt);

public record CreatePaymentRequest(
    Guid ReservationId,
    decimal Amount,
    PaymentMethod Method,
    string? TransactionReference = null);

public record PaymentFilter(PaymentStatus? Status = null, int Page = 1, int PageSize = 10,
    string? SortBy = null, bool SortDescending = false);
