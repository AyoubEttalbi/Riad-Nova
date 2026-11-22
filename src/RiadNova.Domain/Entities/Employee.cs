using System.ComponentModel.DataAnnotations.Schema;
using RiadNova.Domain.Common;

namespace RiadNova.Domain.Entities;

public class Employee : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public DateOnly HireDate { get; set; }
    public bool IsActive { get; set; } = true;
    public string? IdentityUserId { get; set; }
    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();
}
