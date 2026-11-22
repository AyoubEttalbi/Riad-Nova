using RiadNova.Application.DTOs;

namespace RiadNova.Application.Interfaces;

public interface IAlertService
{
    Task<IReadOnlyList<AlertDto>> GetActiveAlertsAsync(CancellationToken ct = default);
}
