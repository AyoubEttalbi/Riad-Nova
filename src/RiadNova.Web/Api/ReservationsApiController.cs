using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Common;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Domain.Enums;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/reservations")]
[Authorize(Policy = "StaffOnly")]
public class ReservationsApiController(IReservationService reservationService) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<ReservationDto>> Search([FromQuery] ReservationFilter filter)
        => reservationService.SearchAsync(filter);

    [HttpGet("{id:guid}")]
    public Task<ReservationDto> GetById(Guid id) => reservationService.GetByIdAsync(id);

    [HttpGet("by-reference/{reference}")]
    public Task<ReservationDto> GetByReference(string reference)
        => reservationService.GetByReferenceAsync(reference);

    [HttpGet("by-customer/{customerId:guid}")]
    public Task<IReadOnlyList<ReservationDto>> ByCustomer(Guid customerId)
        => reservationService.GetByCustomerAsync(customerId);

    [HttpPost]
    public async Task<ActionResult<ReservationDto>> Create([FromBody] CreateReservationRequest request)
    {
        var reservation = await reservationService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = reservation.Id }, reservation);
    }

    [HttpPatch("{id:guid}/status")]
    public Task<ReservationDto> UpdateStatus(Guid id, [FromBody] UpdateStatusRequest request)
        => reservationService.UpdateStatusAsync(id, request.Status);

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        await reservationService.CancelAsync(id);
        return NoContent();
    }
}

public record UpdateStatusRequest(ReservationStatus Status);
