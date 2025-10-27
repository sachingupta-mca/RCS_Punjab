using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Infrastructure.HTTP;
using NotificationService.Repositories.Interfaces;

namespace NotificationService.Infrastructure.Providers;

public abstract class HttpNotificationProviderBase : INotificationProvider
{
    protected IResilientHttpClient ResilientHttpClient { get; }
    private readonly IProviderRepository _providerRepository;

    protected HttpNotificationProviderBase(IResilientHttpClient resilientHttpClient, IProviderRepository providerRepository)
    {
        ResilientHttpClient = resilientHttpClient;
        _providerRepository = providerRepository;
    }

    public abstract string Name { get; }
    protected abstract NotificationChannel Channel { get; }
    protected abstract object BuildPayload(Notification notification, IEnumerable<NotificationRecipient> recipients);
    protected virtual string BuildEndpoint(ProviderConfig config)
    {
        if (!string.IsNullOrWhiteSpace(config.Extra))
        {
            try
            {
                using var document = JsonDocument.Parse(config.Extra);
                if (document.RootElement.TryGetProperty("endpoint", out var endpointProperty) && endpointProperty.ValueKind == JsonValueKind.String)
                {
                    var endpointValue = endpointProperty.GetString();
                    if (!string.IsNullOrWhiteSpace(endpointValue))
                    {
                        return endpointValue!;
                    }
                }
            }
            catch (JsonException)
            {
                // ignore malformed extra configuration and fall back to default endpoint
            }
        }

        return "send";
    }
    protected virtual AuthenticationHeaderValue? BuildAuthenticationHeader(ProviderConfig config) =>
        string.IsNullOrWhiteSpace(config.ApiKey)
            ? null
            : new AuthenticationHeaderValue("Bearer", config.ApiKey);

    protected virtual Task<AuthenticationResult> AuthenticateAsync(ProviderConfig config, CancellationToken cancellationToken)
    {
        var header = BuildAuthenticationHeader(config);
        return Task.FromResult(header is null
            ? AuthenticationResult.Success()
            : AuthenticationResult.Success(header));
    }

    public async Task<ProviderResult> SendAsync(Notification notification, IEnumerable<NotificationRecipient> recipients, CancellationToken cancellationToken)
    {
        var provider = await _providerRepository.GetProviderByNameAsync(Name, cancellationToken);
        if (provider is null)
        {
            return ProviderResult.Fail(null, string.Empty, string.Empty, $"Provider {Name} is not configured");
        }

        if (provider.Channel != (Channel == NotificationChannel.Sms ? ProviderType.Sms : ProviderType.Email))
        {
            return ProviderResult.Fail(null, string.Empty, string.Empty, "Provider channel mismatch");
        }

        var config = await _providerRepository.GetProviderConfigAsync(provider.Id, cancellationToken);
        if (config is null)
        {
            return ProviderResult.Fail(null, string.Empty, string.Empty, $"Provider {Name} missing configuration");
        }

        var configValidation = ValidateProviderConfig(config);
        if (!configValidation.Succeeded)
        {
            return ProviderResult.Fail(string.Empty, configValidation.Error ?? $"Provider {Name} configuration is invalid");
        }

        var payloadObject = BuildPayload(notification, recipients);
        var payload = JsonSerializer.Serialize(payloadObject);
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");

        using var request = new HttpRequestMessage(HttpMethod.Post, CombineUri(config.BaseUrl, BuildEndpoint(config)))
        {
            Content = content
        };

        var authentication = await AuthenticateAsync(config, cancellationToken);
        if (!authentication.Succeeded)
        {
            return ProviderResult.Fail(payload, authentication.Error ?? "Authentication failed");
        }

        if (authentication.Header is not null)
        {
            request.Headers.Authorization = authentication.Header;
        }

        ApplyAdditionalHeaders(request, config, authentication);

        var response = await ResilientHttpClient.SendAsync(Name, request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            return ProviderResult.Ok((int)response.StatusCode, payload, responseBody);
        }

        return ProviderResult.Fail((int)response.StatusCode, payload, responseBody, responseBody);
    }

    protected virtual void ApplyAdditionalHeaders(HttpRequestMessage request, ProviderConfig config, AuthenticationResult authentication)
    {
        // default no-op; override in provider if extra headers required
    }

    protected virtual AuthenticationResult ValidateProviderConfig(ProviderConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.ApiKey))
        {
            return AuthenticationResult.Failure("Provider API key is missing in configuration.");
        }

        return AuthenticationResult.Success();
    }

    protected static string CombineUri(string baseUrl, string endpoint)
    {
        if (string.IsNullOrEmpty(baseUrl))
        {
            return endpoint;
        }

        return baseUrl.TrimEnd('/') + "/" + endpoint.TrimStart('/');
    }

    protected readonly record struct AuthenticationResult(bool Succeeded, AuthenticationHeaderValue? Header, string? Error)
    {
        public static AuthenticationResult Success(AuthenticationHeaderValue? header = null) => new(true, header, null);
        public static AuthenticationResult Failure(string error) => new(false, null, error);
    }
}
