using RiadNova.Domain.Common;
using RiadNova.Domain.Enums;

namespace RiadNova.Domain.Entities;

public class Notification : BaseEntity
{
    public string RecipientEmail { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; } = NotificationType.Info;
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
}
