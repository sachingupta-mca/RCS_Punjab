using NotificationService.Domain.Enums;

namespace NotificationService.DTOs;

public class NotificationResponse
{
    public Guid NotificationId { get; set; }
    public NotificationStatus Status { get; set; }
    public NotificationPriority Priority { get; set; }
    public DateTime? SendAtUtc { get; set; }
}
