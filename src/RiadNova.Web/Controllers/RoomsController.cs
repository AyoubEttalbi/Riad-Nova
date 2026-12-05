using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Controllers;

public class RoomsController(IRoomTypeService roomTypeService) : Controller
{
    public async Task<IActionResult> Index(string? search, CancellationToken ct)
    {
        var types = await roomTypeService.GetAllAsync(ct: ct);
        if (!string.IsNullOrWhiteSpace(search))
        {
            types = types
                .Where(type => type.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || type.Description.Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        ViewBag.Search = search;
        return View(types);
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
        => View(await roomTypeService.GetByIdAsync(id, ct));
}
