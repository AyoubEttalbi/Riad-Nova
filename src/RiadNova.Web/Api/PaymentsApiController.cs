using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Common;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/payments")]
[Authorize(Policy = "StaffOnly")]
public class PaymentsApiController(IPaymentService paymentService) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<PaymentDto>> Search([FromQuery] PaymentFilter filter)
        => paymentService.SearchAsync(filter);

    [HttpGet("by-reservation/{reservationId:guid}")]
    public Task<PaymentDto?> ByReservation(Guid reservationId)
        => paymentService.GetByReservationAsync(reservationId);

    [HttpPost]
    public async Task<ActionResult<PaymentDto>> Create([FromBody] CreatePaymentRequest request)
    {
        var payment = await paymentService.CreateAsync(request);
        return CreatedAtAction(nameof(ByReservation), new { reservationId = payment.ReservationId }, payment);
    }
}
