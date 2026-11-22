using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Common.Exceptions;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Infrastructure.Identity;

namespace RiadNova.Web.Controllers;

[Authorize]
public class MyReservationsController(
    IReservationService reservationService,
    ICustomerService customerService,
    IPdfService pdfService,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var customer = await GetCurrentCustomerAsync();
        if (customer is null)
            return View(Array.Empty<ReservationDto>());

        return View(await reservationService.GetByCustomerAsync(customer.Id, ct));
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var reservation = await reservationService.GetByIdAsync(id, ct);
        if (!await IsOwnerAsync(reservation, ct))
            return Forbid();

        return View(reservation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var reservation = await reservationService.GetByIdAsync(id, ct);
        if (!await IsOwnerAsync(reservation, ct))
            return Forbid();

        try
        {
            await reservationService.CancelAsync(id, ct);
            TempData["Success"] = "Reservation cancelled.";
        }
        catch (BusinessRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Pdf(Guid id, CancellationToken ct)
    {
        var reservation = await reservationService.GetByIdAsync(id, ct);
        if (!await IsOwnerAsync(reservation, ct))
            return Forbid();

        var pdf = pdfService.GenerateReservationVoucher(reservation);
        return File(pdf, "application/pdf", $"reservation-{reservation.Reference}.pdf");
    }

    private async Task<CustomerDto?> GetCurrentCustomerAsync()
    {
        var user = await userManager.GetUserAsync(User);
        return user is null ? null : await customerService.GetByIdentityUserIdAsync(user.Id);
    }

    private async Task<bool> IsOwnerAsync(ReservationDto reservation, CancellationToken ct)
    {
        if (User.IsInRole("Admin") || User.IsInRole("Receptionist"))
            return true;

        var customer = await GetCurrentCustomerAsync();
        return customer is not null && customer.Id == reservation.CustomerId;
    }
}
