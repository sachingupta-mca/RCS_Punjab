using NotificationService.Domain.Enums;

namespace NotificationService.DTOs;

public class ProviderDetailDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public ProviderType Channel { get; init; }
    public bool IsEnabled { get; init; }
    public int Order { get; init; }
    public ProviderConfigurationDto? Configuration { get; init; }
}
