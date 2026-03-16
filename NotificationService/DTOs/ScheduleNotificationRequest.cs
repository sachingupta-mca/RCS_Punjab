using NotificationService.Domain.Enums;

namespace NotificationService.DTOs;

public class ScheduleNotificationRequest : SendNotificationRequest
{
    public DateTime SendAtUtc { get; set; }
}
