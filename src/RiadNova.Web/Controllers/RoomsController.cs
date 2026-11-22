using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Controllers;

public class RoomsController(IRoomTypeService roomTypeService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
        => View(await roomTypeService.GetAllAsync(ct: ct));

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
        => View(await roomTypeService.GetByIdAsync(id, ct));
}
