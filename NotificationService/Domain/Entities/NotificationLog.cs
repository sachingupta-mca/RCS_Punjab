namespace NotificationService.Domain.Entities;

public class NotificationLog
{
    public Guid Id { get; set; }
    public Guid NotificationId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public int Attempt { get; set; }
    public int? StatusCode { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Error { get; set; }
    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }
    public string? ExternalReference { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
