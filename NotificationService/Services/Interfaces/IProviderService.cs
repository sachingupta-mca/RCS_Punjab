using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Services.Interfaces;

public interface IProviderService
{
    Task<IReadOnlyCollection<Provider>> GetProvidersAsync(ProviderType providerType, CancellationToken cancellationToken);
    Task<ProviderConfig?> GetProviderConfigAsync(Guid providerId, CancellationToken cancellationToken);
    Task<Provider?> GetProviderByNameAsync(string name, CancellationToken cancellationToken);
}
