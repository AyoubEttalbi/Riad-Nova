using RiadNova.Domain.Common;
using RiadNova.Domain.Enums;

namespace RiadNova.Domain.Entities;

public class Room : BaseEntity
{
    public string Number { get; set; } = string.Empty;
    public int Floor { get; set; }
    public RoomStatus Status { get; set; } = RoomStatus.Available;
    public Guid RoomTypeId { get; set; }
    public RoomType RoomType { get; set; } = null!;
    public ICollection<ReservationRoom> Reservations { get; set; } = new List<ReservationRoom>();
}
