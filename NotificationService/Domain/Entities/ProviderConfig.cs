namespace NotificationService.Domain.Entities;

public class ProviderConfig
{
    public Guid ProviderId { get; set; }
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string? Secret { get; set; }
    public int TimeoutSeconds { get; set; }
    public int RatePerSecond { get; set; }
    public int MaxRetries { get; set; }
    public string? Extra { get; set; }
}
