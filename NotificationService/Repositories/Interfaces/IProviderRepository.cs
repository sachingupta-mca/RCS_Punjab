using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Repositories.Interfaces;

public interface IProviderRepository
{
    Task<IReadOnlyCollection<Provider>> GetProvidersAsync(ProviderType channel, CancellationToken cancellationToken);
    Task<ProviderConfig?> GetProviderConfigAsync(Guid providerId, CancellationToken cancellationToken);
    Task<Provider?> GetProviderByNameAsync(string name, CancellationToken cancellationToken);
}
