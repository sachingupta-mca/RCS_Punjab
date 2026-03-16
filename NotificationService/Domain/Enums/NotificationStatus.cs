namespace NotificationService.Domain.Enums;

public enum NotificationStatus
{
    Draft = 0,
    Scheduled = 1,
    Pending = 2,
    Sent = 3,
    PartiallySent = 4,
    Failed = 5,
    Cancelled = 6
}
