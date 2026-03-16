namespace NotificationService.DTOs;

public class EmailScheduleNotificationRequest : EmailSendNotificationRequest
{
    public DateTime SendAtUtc { get; set; }
}
