using System.ComponentModel.DataAnnotations.Schema;
using RiadNova.Domain.Common;

namespace RiadNova.Domain.Entities;

public class Customer : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? IdentityUserId { get; set; }
    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
