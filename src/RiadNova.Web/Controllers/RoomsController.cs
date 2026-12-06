using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Controllers;

public class RoomsController(IRoomTypeService roomTypeService) : Controller
{
    public async Task<IActionResult> Index(string? search, string? sort, CancellationToken ct)
    {
        var types = await roomTypeService.GetAllAsync(ct: ct);
        if (!string.IsNullOrWhiteSpace(search))
        {
            types = types
                .Where(type => type.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || (type.Description ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var canonicalSort = sort?.ToLowerInvariant();
        types = canonicalSort switch
        {
            "price" => types.OrderBy(type => type.BasePrice).ToList(),
            "capacity" => types.OrderBy(type => type.Capacity).ToList(),
            _ => types.OrderBy(type => type.Name).ToList()
        };

        ViewBag.Search = search;
        ViewBag.Sort = canonicalSort;
        return View(types);
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
        => View(await roomTypeService.GetByIdAsync(id, ct));
}
