using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/exports")]
[Authorize(Policy = "StaffOnly")]
public class ExportsApiController(
    IReservationService reservationService,
    ICustomerService customerService,
    IExcelService excelService,
    ICsvService csvService) : ControllerBase
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("reservations")]
    public async Task<IActionResult> ExportReservations([FromQuery] string format = "excel")
    {
        var data = await reservationService.SearchAsync(new ReservationFilter(Page: 1, PageSize: 100));
        return ExportFile(data.Items, "Reservations", format, "reservations");
    }

    [HttpGet("customers")]
    public async Task<IActionResult> ExportCustomers([FromQuery] string format = "excel")
    {
        var data = await customerService.GetAllAsync();
        return ExportFile(data, "Customers", format, "customers");
    }

    [HttpPost("customers/import")]
    public async Task<IActionResult> ImportCustomers([FromQuery] string format = "csv", IFormFile? file = null)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "The uploaded file is empty." });

        await using var stream = file.OpenReadStream();
        var rows = format.Equals("csv", StringComparison.OrdinalIgnoreCase)
            ? csvService.Import<SaveCustomerRequest>(stream)
            : excelService.Import<SaveCustomerRequest>(stream);

        var created = 0;
        var failed = 0;
        foreach (var row in rows)
        {
            try
            {
                await customerService.CreateAsync(row);
                created++;
            }
            catch (Exception)
            {
                failed++;
            }
        }

        return Ok(new { imported = created, failed, total = rows.Count });
    }

    private FileContentResult ExportFile<T>(IEnumerable<T> rows, string sheetName, string format, string fileName)
    {
        if (format.Equals("csv", StringComparison.OrdinalIgnoreCase))
            return File(csvService.Export(rows), "text/csv", $"{fileName}.csv");

        return File(excelService.Export(rows, sheetName), ExcelContentType, $"{fileName}.xlsx");
    }
}
