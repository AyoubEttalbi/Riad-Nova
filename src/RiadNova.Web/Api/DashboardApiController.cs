using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = "StaffOnly")]
public class DashboardApiController(IDashboardService dashboardService) : ControllerBase
{
    [HttpGet]
    public Task<DashboardStatsDto> Get() => dashboardService.GetStatsAsync();
}
