using NotificationService.Domain.Enums;
using NotificationService.DTOs;
using NotificationService.Infrastructure.Providers;
using NotificationService.Repositories.Interfaces;
using NotificationService.Services.Interfaces;

namespace NotificationService.Services;

public class ProviderFactory : IProviderFactory
{
    private readonly IProviderRepository _providerRepository;
    private readonly IReadOnlyDictionary<string, INotificationProvider> _providersByName;

    public ProviderFactory(IProviderRepository providerRepository, IEnumerable<INotificationProvider> providers)
    {
        _providerRepository = providerRepository;
        _providersByName = providers.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyList<INotificationProvider>> GetProvidersAsync(NotificationChannel channel, string? overrideProviderName, CancellationToken cancellationToken)
    {
        var result = new List<INotificationProvider>();

        if (!string.IsNullOrWhiteSpace(overrideProviderName) &&
            _providersByName.TryGetValue(overrideProviderName, out var overrideProvider))
        {
            result.Add(overrideProvider);
            return result;
        }

        var providerType = channel == NotificationChannel.Sms ? ProviderType.Sms : ProviderType.Email;
        var providers = await _providerRepository.GetProvidersAsync(providerType, cancellationToken);

        foreach (var provider in providers.Where(p => p.IsEnabled).OrderBy(p => p.Order))
        {
            if (_providersByName.TryGetValue(provider.Name, out var implementation))
            {
                result.Add(implementation);
            }
        }

        return result;
    }

    public async Task<ProviderDetailDto?> GetProviderInfoAsync(string providerName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(providerName))
        {
            return null;
        }

        var provider = await _providerRepository.GetProviderByNameAsync(providerName, cancellationToken);
        if (provider is null)
        {
            return null;
        }

        var config = await _providerRepository.GetProviderConfigAsync(provider.Id, cancellationToken);

        return new ProviderDetailDto
        {
            Id = provider.Id,
            Name = provider.Name,
            Channel = provider.Channel,
            IsEnabled = provider.IsEnabled,
            Order = provider.Order,
            Configuration = config is null ? null : new ProviderConfigurationDto
            {
                BaseUrl = config.BaseUrl,
                TimeoutSeconds = config.TimeoutSeconds,
                RatePerSecond = config.RatePerSecond,
                MaxRetries = config.MaxRetries
            }
        };
    }
}
