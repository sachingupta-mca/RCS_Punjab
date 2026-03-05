using NotificationService.Domain.Enums;

namespace NotificationService.Domain.Entities;

public class Provider
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ProviderType Channel { get; set; }
    public bool IsEnabled { get; set; }
    public int Order { get; set; }
}
