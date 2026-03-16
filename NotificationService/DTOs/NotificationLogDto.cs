namespace NotificationService.DTOs;

public class NotificationLogDto
{
    public string Provider { get; set; } = string.Empty;
    public int Attempt { get; set; }
    public int? StatusCode { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Error { get; set; }
    public string? ExternalReference { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
