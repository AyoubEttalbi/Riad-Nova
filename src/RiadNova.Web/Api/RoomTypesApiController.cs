using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/room-types")]
[Authorize(Policy = "StaffOnly")]
public class RoomTypesApiController(
    IRoomTypeService roomTypeService,
    IWebHostEnvironment environment,
    ILogger<RoomTypesApiController> logger) : ControllerBase
{
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private static readonly Dictionary<string, byte[][]> ImageSignatures = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".png"] = [[0x89, 0x50, 0x4E, 0x47]],
        [".gif"] = [[0x47, 0x49, 0x46, 0x38]],
        [".webp"] = [[0x52, 0x49, 0x46, 0x46]]
    };

    [HttpPost("images")]
    [Authorize(Policy = "AdminOnly")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> UploadImages([FromForm] List<IFormFile> files, CancellationToken ct)
    {
        if (files.Count == 0)
            return BadRequest(new { message = "Choose at least one image." });

        var folder = Path.Combine(environment.WebRootPath, "uploads", "room-types");
        Directory.CreateDirectory(folder);
        var urls = new List<string>();

        foreach (var file in files)
        {
            var extension = Path.GetExtension(file.FileName);
            if (!ImageSignatures.TryGetValue(extension, out var signatures))
                return BadRequest(new { message = $"{file.FileName}: only JPG, PNG, GIF or WEBP images are allowed." });
            if (file.Length == 0 || file.Length > MaxImageBytes)
                return BadRequest(new { message = $"{file.FileName}: images must be between 1 byte and 5 MB." });

            await using var input = file.OpenReadStream();
            var header = new byte[8];
            var read = await input.ReadAsync(header, ct);
            if (!signatures.Any(signature => read >= signature.Length && header.Take(signature.Length).SequenceEqual(signature)))
                return BadRequest(new { message = $"{file.FileName} is not a valid image." });
            input.Position = 0;

            var name = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            await using (var output = System.IO.File.Create(Path.Combine(folder, name)))
                await input.CopyToAsync(output, ct);

            urls.Add($"/uploads/room-types/{name}");
        }

        logger.LogInformation("Uploaded {Count} room type image(s)", urls.Count);
        return Ok(new { urls });
    }

    [HttpGet]
    [AllowAnonymous]
    public Task<IReadOnlyList<RoomTypeDto>> GetAll([FromQuery] bool includeInactive = false)
        => roomTypeService.GetAllAsync(includeInactive);

    [HttpGet("{id:guid}")]
    public Task<RoomTypeDto> GetById(Guid id) => roomTypeService.GetByIdAsync(id);

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<RoomTypeDto>> Create([FromBody] SaveRoomTypeRequest request)
    {
        var type = await roomTypeService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = type.Id }, type);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public Task<RoomTypeDto> Update(Guid id, [FromBody] SaveRoomTypeRequest request)
        => roomTypeService.UpdateAsync(id, request);

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await roomTypeService.DeleteAsync(id);
        return NoContent();
    }
}
