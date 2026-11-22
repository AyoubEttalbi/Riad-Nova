using RiadNova.Application.Common;
using RiadNova.Application.DTOs;

namespace RiadNova.Application.Interfaces;

public interface IPaymentService
{
    Task<PagedResult<PaymentDto>> SearchAsync(PaymentFilter filter, CancellationToken ct = default);
    Task<PaymentDto?> GetByReservationAsync(Guid reservationId, CancellationToken ct = default);
    Task<PaymentDto> CreateAsync(CreatePaymentRequest request, CancellationToken ct = default);
}
