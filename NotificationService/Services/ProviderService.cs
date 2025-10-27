using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Repositories.Interfaces;
using NotificationService.Services.Interfaces;

namespace NotificationService.Services;

public class ProviderService : IProviderService
{
    private readonly IProviderRepository _providerRepository;

    public ProviderService(IProviderRepository providerRepository)
    {
        _providerRepository = providerRepository;
    }

    public Task<IReadOnlyCollection<Provider>> GetProvidersAsync(ProviderType providerType, CancellationToken cancellationToken)
    {
        return _providerRepository.GetProvidersAsync(providerType, cancellationToken);
    }

    public Task<ProviderConfig?> GetProviderConfigAsync(Guid providerId, CancellationToken cancellationToken)
    {
        return _providerRepository.GetProviderConfigAsync(providerId, cancellationToken);
    }

    public Task<Provider?> GetProviderByNameAsync(string name, CancellationToken cancellationToken)
    {
        return _providerRepository.GetProviderByNameAsync(name, cancellationToken);
    }
}
