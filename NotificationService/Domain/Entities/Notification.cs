using NotificationService.Domain.Enums;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Domain.Entities;

public class Notification
{
    public Guid Id { get; set; }
    public NotificationChannel Channel { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public string? TemplateKey { get; set; }
    public NotificationTokens Tokens { get; set; } = NotificationTokens.Empty;
    public NotificationPriority Priority { get; set; }
    public NotificationStatus Status { get; set; }
    public DateTime? SendAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public Guid? UpdatedBy { get; set; }
    public string? LastProvider { get; set; }
    public int RetryCount { get; set; }
}
