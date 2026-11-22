using RiadNova.Application.Common;
using RiadNova.Application.DTOs;
using RiadNova.Domain.Enums;

namespace RiadNova.Application.Interfaces;

public interface IReservationService
{
    Task<PagedResult<ReservationDto>> SearchAsync(ReservationFilter filter, CancellationToken ct = default);
    Task<ReservationDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<ReservationDto> GetByReferenceAsync(string reference, CancellationToken ct = default);
    Task<IReadOnlyList<ReservationDto>> GetByCustomerAsync(Guid customerId, CancellationToken ct = default);
    Task<ReservationDto> CreateAsync(CreateReservationRequest request, CancellationToken ct = default);
    Task<ReservationDto> UpdateStatusAsync(Guid id, ReservationStatus status, CancellationToken ct = default);
    Task CancelAsync(Guid id, CancellationToken ct = default);
}
