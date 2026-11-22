using RiadNova.Application.Common;
using RiadNova.Application.DTOs;

namespace RiadNova.Application.Interfaces;

public interface IRoomService
{
    Task<PagedResult<RoomDto>> SearchAsync(RoomFilter filter, CancellationToken ct = default);
    Task<RoomDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<RoomDto>> GetAvailableAsync(DateOnly checkIn, DateOnly checkOut, Guid? roomTypeId = null, CancellationToken ct = default);
    Task<RoomDto> CreateAsync(SaveRoomRequest request, CancellationToken ct = default);
    Task<RoomDto> UpdateAsync(Guid id, SaveRoomRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
