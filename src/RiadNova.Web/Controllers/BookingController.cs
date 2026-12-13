using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Common.Exceptions;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;
using RiadNova.Infrastructure.Identity;
using RiadNova.Web.Models;

namespace RiadNova.Web.Controllers;

[Authorize]
public class BookingController(
    IRoomService roomService,
    IRoomTypeService roomTypeService,
    IReservationService reservationService,
    ICustomerService customerService,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Create(DateOnly? checkIn, DateOnly? checkOut, Guid? roomTypeId, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = checkIn is { } requestedStart && requestedStart >= today ? requestedStart : today.AddDays(1);
        var end = checkOut is { } requestedEnd && requestedEnd > start ? requestedEnd : start.AddDays(2);
        if (end <= start)
            end = start.AddDays(1);

        var model = new BookingViewModel { CheckIn = start, CheckOut = end, Searched = true };

        try
        {
            model.AvailableRooms = await roomService.GetAvailableAsync(start, end, roomTypeId, ct);
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        await LoadRoomTypesAsync(model, ct);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingViewModel model, Guid? roomTypeId, CancellationToken ct)
    {
        if (!ModelState.IsValid || model.CheckOut <= model.CheckIn)
        {
            ModelState.AddModelError(string.Empty, "Please provide valid dates (check-out after check-in).");
            await LoadAvailabilityAsync(model, roomTypeId, ct);
            return View(model);
        }

        var customer = await GetCurrentCustomerAsync();
        if (customer is null)
        {
            TempData["Error"] = "Your customer profile is missing. Please contact the reception.";
            return RedirectToAction("Index", "Home");
        }

        if (model.SelectedRoomIds.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Please select at least one room.");
            await LoadAvailabilityAsync(model, roomTypeId, ct);
            return View(model);
        }

        try
        {
            var reservation = await reservationService.CreateAsync(new CreateReservationRequest(
                customer.Id,
                model.CheckIn,
                model.CheckOut,
                model.SelectedRoomIds));

            TempData["Success"] = $"Reservation {reservation.Reference} created.";
            return RedirectToAction("Details", "MyReservations", new { id = reservation.Id });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadAvailabilityAsync(model, roomTypeId, ct);
            return View(model);
        }
    }

    private async Task LoadAvailabilityAsync(BookingViewModel model, Guid? roomTypeId, CancellationToken ct)
    {
        model.Searched = true;
        try
        {
            model.AvailableRooms = await roomService.GetAvailableAsync(model.CheckIn, model.CheckOut, roomTypeId, ct);
        }
        catch (BusinessRuleException)
        {
            model.AvailableRooms = [];
        }

        await LoadRoomTypesAsync(model, ct);
    }

    private async Task LoadRoomTypesAsync(BookingViewModel model, CancellationToken ct)
    {
        var types = await roomTypeService.GetAllAsync(ct: ct);
        model.RoomTypes = types.ToDictionary(type => type.Id);
    }

    private async Task<CustomerDto?> GetCurrentCustomerAsync()
    {
        var user = await userManager.GetUserAsync(User);
        return user is null ? null : await customerService.GetByIdentityUserIdAsync(user.Id);
    }
}
