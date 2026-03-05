using NotificationService.Domain.Enums;
using NotificationService.DTOs;
using NotificationService.Infrastructure.Providers;

namespace NotificationService.Services.Interfaces;

public interface IProviderFactory
{
    Task<IReadOnlyList<INotificationProvider>> GetProvidersAsync(NotificationChannel channel, string? overrideProviderName, CancellationToken cancellationToken);
    Task<ProviderDetailDto?> GetProviderInfoAsync(string providerName, CancellationToken cancellationToken);
}
