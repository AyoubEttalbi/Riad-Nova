using System.ComponentModel.DataAnnotations;
using RiadNova.Application.DTOs;

namespace RiadNova.Web.Models;

public class BookingViewModel
{
    [Required, DataType(DataType.Date)]
    [Display(Name = "Check-in")]
    public DateOnly CheckIn { get; set; }

    [Required, DataType(DataType.Date)]
    [Display(Name = "Check-out")]
    public DateOnly CheckOut { get; set; }

    public List<Guid> SelectedRoomIds { get; set; } = [];

    public bool Searched { get; set; }

    public IReadOnlyList<RoomDto> AvailableRooms { get; set; } = [];
}
