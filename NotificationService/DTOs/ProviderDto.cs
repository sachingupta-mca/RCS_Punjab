using NotificationService.Domain.Enums;

namespace NotificationService.DTOs;

public class ProviderDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ProviderType Channel { get; set; }
    public bool IsEnabled { get; set; }
    public int Order { get; set; }
    public ProviderConfigurationDto? Configuration { get; set; }
}

public class ProviderConfigurationDto
{
    public string BaseUrl { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; }
    public int RatePerSecond { get; set; }
    public int MaxRetries { get; set; }
}
