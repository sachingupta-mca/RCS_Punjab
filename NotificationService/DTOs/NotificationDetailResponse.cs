using NotificationService.Domain.Enums;

namespace NotificationService.DTOs;

public class NotificationDetailResponse
{
    public Guid NotificationId { get; set; }
    public NotificationChannel Channel { get; set; }
    public NotificationStatus Status { get; set; }
    public NotificationPriority Priority { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public string? TemplateKey { get; set; }
    public DateTime? SendAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public IEnumerable<NotificationRecipientDto> Recipients { get; set; } = Enumerable.Empty<NotificationRecipientDto>();
    public IEnumerable<NotificationLogDto> Logs { get; set; } = Enumerable.Empty<NotificationLogDto>();
}
