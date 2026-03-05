namespace NotificationService.DTOs;

public class SmsScheduleNotificationRequest : SmsSendNotificationRequest
{
    public DateTime SendAtUtc { get; set; }
}
