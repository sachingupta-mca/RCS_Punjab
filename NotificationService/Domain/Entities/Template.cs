using NotificationService.Domain.Enums;

namespace NotificationService.Domain.Entities;

public class Template
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public NotificationChannel Channel { get; set; }
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public string Locale { get; set; } = "en-IN";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}
