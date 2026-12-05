using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/room-types")]
[Authorize(Policy = "StaffOnly")]
public class RoomTypesApiController(IRoomTypeService roomTypeService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public Task<IReadOnlyList<RoomTypeDto>> GetAll([FromQuery] bool includeInactive = false)
        => roomTypeService.GetAllAsync(includeInactive);

    [HttpGet("{id:guid}")]
    public Task<RoomTypeDto> GetById(Guid id) => roomTypeService.GetByIdAsync(id);

    [HttpPost]
    [Authorize(Policy = "StaffOnly")]
    public async Task<ActionResult<RoomTypeDto>> Create([FromBody] SaveRoomTypeRequest request)
    {
        var type = await roomTypeService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = type.Id }, type);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "StaffOnly")]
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
