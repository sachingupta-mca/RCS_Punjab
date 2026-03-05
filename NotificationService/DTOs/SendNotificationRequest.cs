using NotificationService.Domain.Enums;

namespace NotificationService.DTOs;

public class SendNotificationRequest
{
    public NotificationChannel Channel { get; set; }
    public string? TemplateKey { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public NotificationPriority? Priority { get; set; }
    public Dictionary<string, string>? Tokens { get; set; }
    public List<NotificationRecipientDto> Recipients { get; set; } = new();
    public string? ProviderOverride { get; set; }
}
