using NotificationService.Domain.Enums;

namespace NotificationService.DTOs;

public class NotificationQueryRequest
{
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public NotificationStatus? Status { get; set; }
    public NotificationChannel? Channel { get; set; }
    public NotificationPriority? Priority { get; set; }
    public string? Provider { get; set; }
    public string? Recipient { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}
