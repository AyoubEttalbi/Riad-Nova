using System.ComponentModel.DataAnnotations.Schema;
using RiadNova.Domain.Common;
using RiadNova.Domain.Enums;

namespace RiadNova.Domain.Entities;

public class Reservation : BaseEntity
{
    public string Reference { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    public decimal TotalPrice { get; set; }
    public string? Notes { get; set; }
    public ICollection<ReservationRoom> Rooms { get; set; } = new List<ReservationRoom>();
    public Payment? Payment { get; set; }

    [NotMapped]
    public int Nights => CheckOut.DayNumber - CheckIn.DayNumber;
    public bool IsActive => Status != ReservationStatus.Cancelled;
}
