using NotificationService.Domain.Enums;

namespace NotificationService.DTOs;

public class TemplateDto
{
    public Guid Id { get; init; }
    public string Key { get; init; } = string.Empty;
    public NotificationChannel Channel { get; init; }
    public string? Subject { get; init; }
    public string Body { get; init; } = string.Empty;
    public string Locale { get; init; } = string.Empty;
}
