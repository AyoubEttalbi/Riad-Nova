using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/documents")]
[Authorize(Policy = "StaffOnly")]
public class DocumentsApiController(IReservationService reservationService, IPdfService pdfService) : ControllerBase
{
    [HttpGet("reservations/{id:guid}/pdf")]
    public async Task<IActionResult> ReservationVoucher(Guid id)
    {
        var reservation = await reservationService.GetByIdAsync(id);
        var pdf = pdfService.GenerateReservationVoucher(reservation);
        return File(pdf, "application/pdf", $"reservation-{reservation.Reference}.pdf");
    }

    [HttpGet("reservations/{id:guid}/qr")]
    public async Task<IActionResult> ReservationQr(Guid id, [FromServices] IQrCodeService qrCodeService)
    {
        var reservation = await reservationService.GetByIdAsync(id);
        var content = $"RIADNOVA|{reservation.Reference}|{reservation.CheckIn:yyyy-MM-dd}|{reservation.CheckOut:yyyy-MM-dd}|{reservation.TotalPrice:0.00}";
        return File(qrCodeService.GeneratePng(content, 12), "image/png");
    }
}
