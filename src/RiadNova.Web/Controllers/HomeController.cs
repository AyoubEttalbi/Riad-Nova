using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Interfaces;
using RiadNova.Web.Models;

namespace RiadNova.Web.Controllers;

public class HomeController(IRoomTypeService roomTypeService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var roomTypes = await roomTypeService.GetAllAsync(ct: ct);
        return View(roomTypes);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
