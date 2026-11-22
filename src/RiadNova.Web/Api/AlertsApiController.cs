using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/alerts")]
[Authorize(Policy = "StaffOnly")]
public class AlertsApiController(IAlertService alertService) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<AlertDto>> GetAlerts(CancellationToken ct)
        => alertService.GetActiveAlertsAsync(ct);
}
