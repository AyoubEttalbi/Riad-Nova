using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiadNova.Application.Common;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;

namespace RiadNova.Web.Api;

[ApiController]
[Route("api/rooms")]
[Authorize(Policy = "StaffOnly")]
public class RoomsApiController(IRoomService roomService) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<RoomDto>> Search([FromQuery] RoomFilter filter)
        => roomService.SearchAsync(filter);

    [HttpGet("{id:guid}")]
    public Task<RoomDto> GetById(Guid id) => roomService.GetByIdAsync(id);

    [HttpGet("available")]
    [AllowAnonymous]
    public Task<IReadOnlyList<RoomDto>> Available(
        [FromQuery] DateOnly checkIn,
        [FromQuery] DateOnly checkOut,
        [FromQuery] Guid? roomTypeId)
        => roomService.GetAvailableAsync(checkIn, checkOut, roomTypeId);

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<RoomDto>> Create([FromBody] SaveRoomRequest request)
    {
        var room = await roomService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = room.Id }, room);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RoomDto>> Update(Guid id, [FromBody] SaveRoomRequest request)
    {
        if (!User.IsInRole(UserRoles.Admin))
        {
            var current = await roomService.GetByIdAsync(id);
            var onlyStatusChanged = current.Number == request.Number
                && current.Floor == request.Floor
                && current.RoomTypeId == request.RoomTypeId;
            if (!onlyStatusChanged)
                return Problem(statusCode: StatusCodes.Status403Forbidden,
                    detail: "Receptionists can only change a room's status.");
        }

        return await roomService.UpdateAsync(id, request);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await roomService.DeleteAsync(id);
        return NoContent();
    }
}
