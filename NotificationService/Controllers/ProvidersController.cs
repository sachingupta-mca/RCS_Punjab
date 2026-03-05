using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.DTOs;
using NotificationService.Services.Interfaces;

namespace NotificationService.Controllers;

[ApiController]
[Route("api/providers")]
[Authorize]
public class ProvidersController : ControllerBase
{
    private readonly IProviderService _providerService;

    public ProvidersController(IProviderService providerService)
    {
        _providerService = providerService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ProviderDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProviders([FromQuery] string? channel, CancellationToken cancellationToken)
    {
        ProviderType? providerType = ParseProviderType(channel);
        var result = new List<ProviderDto>();

        if (providerType.HasValue)
        {
            var providers = await _providerService.GetProvidersAsync(providerType.Value, cancellationToken);
            result.AddRange(await MapAsync(providers, cancellationToken));
        }
        else
        {
            var smsProviders = await _providerService.GetProvidersAsync(ProviderType.Sms, cancellationToken);
            result.AddRange(await MapAsync(smsProviders, cancellationToken));

            var emailProviders = await _providerService.GetProvidersAsync(ProviderType.Email, cancellationToken);
            result.AddRange(await MapAsync(emailProviders, cancellationToken));
        }

        return Ok(result.OrderBy(p => p.Channel).ThenBy(p => p.Order));
    }

    [HttpGet("{name}")]
    [ProducesResponseType(typeof(ProviderDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProvider(string name, CancellationToken cancellationToken)
    {
        var provider = await _providerService.GetProviderByNameAsync(name, cancellationToken);
        if (provider is null)
        {
            return NotFound();
        }

        var config = await _providerService.GetProviderConfigAsync(provider.Id, cancellationToken);

        return Ok(new ProviderDetailDto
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
        });
    }

    private async Task<IEnumerable<ProviderDto>> MapAsync(IEnumerable<Provider> providers, CancellationToken cancellationToken)
    {
        var list = new List<ProviderDto>();
        foreach (var provider in providers)
        {
            var config = await _providerService.GetProviderConfigAsync(provider.Id, cancellationToken);
            list.Add(new ProviderDto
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
            });
        }

        return list;
    }

    private static ProviderType? ParseProviderType(string? channel)
    {
        if (string.IsNullOrWhiteSpace(channel))
        {
            return null;
        }

        return channel.Equals("sms", StringComparison.OrdinalIgnoreCase)
            ? ProviderType.Sms
            : channel.Equals("email", StringComparison.OrdinalIgnoreCase)
                ? ProviderType.Email
                : null;
    }
}
