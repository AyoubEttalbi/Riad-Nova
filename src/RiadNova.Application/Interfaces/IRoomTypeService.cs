using RiadNova.Application.DTOs;

namespace RiadNova.Application.Interfaces;

public interface IRoomTypeService
{
    Task<IReadOnlyList<RoomTypeDto>> GetAllAsync(bool includeInactive = false, CancellationToken ct = default);
    Task<RoomTypeDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<RoomTypeDto> CreateAsync(SaveRoomTypeRequest request, CancellationToken ct = default);
    Task<RoomTypeDto> UpdateAsync(Guid id, SaveRoomTypeRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
