using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Infrastructure.HTTP;
using NotificationService.Repositories.Interfaces;

namespace NotificationService.Infrastructure.Providers.Email;

public class NicEmailProvider : HttpNotificationProviderBase, IEmailProvider
{
    public NicEmailProvider(IResilientHttpClient resilientHttpClient, IProviderRepository providerRepository)
        : base(resilientHttpClient, providerRepository)
    {
    }

    public override string Name => "NicEmailProvider";
    protected override NotificationChannel Channel => NotificationChannel.Email;

    protected override object BuildPayload(Notification notification, IEnumerable<NotificationRecipient> recipients)
    {
        return new
        {
            channel = "email",
            templateKey = notification.TemplateKey,
            subject = notification.Subject,
            body = notification.Body,
            tokens = notification.Tokens.ToDictionary(),
            recipients = recipients.Select(r => new { email = r.Address, r.Name })
        };
    }

    protected override async Task<AuthenticationResult> AuthenticateAsync(ProviderConfig config, CancellationToken cancellationToken)
    {
        var options = ParseAuthOptions(config.Extra);
        if (options is null || string.IsNullOrWhiteSpace(options.Username) || string.IsNullOrWhiteSpace(options.Password))
        {
            return await base.AuthenticateAsync(config, cancellationToken);
        }

        var endpoint = CombineUri(config.BaseUrl, options.Endpoint ?? "auth/login");
        var payload = JsonSerializer.Serialize(new
        {
            username = options.Username,
            password = options.Password
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };

        var response = await ResilientHttpClient.SendAsync(Name, request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return AuthenticationResult.Failure($"NIC Email authentication failed: {(int)response.StatusCode} {responseBody}");
        }

        var token = ExtractTokenFromResponse(responseBody);
        if (string.IsNullOrWhiteSpace(token))
        {
            return AuthenticationResult.Failure("NIC Email authentication response did not contain an access token.");
        }

        return AuthenticationResult.Success(new AuthenticationHeaderValue("Bearer", token));
    }

    protected override void ApplyAdditionalHeaders(HttpRequestMessage request, ProviderConfig config, AuthenticationResult authentication)
    {
        if (!string.IsNullOrWhiteSpace(config.ApiKey))
        {
            request.Headers.TryAddWithoutValidation("X-API-Key", config.ApiKey);
        }
    }

    protected override AuthenticationResult ValidateProviderConfig(ProviderConfig config)
    {
        var validation = base.ValidateProviderConfig(config);
        if (validation.Succeeded)
        {
            return validation;
        }

        var options = ParseAuthOptions(config.Extra);
        if (options is null)
        {
            return AuthenticationResult.Failure("NIC Email provider configuration requires either an API key or username/password credentials.");
        }

        if (string.IsNullOrWhiteSpace(options.Username) || string.IsNullOrWhiteSpace(options.Password))
        {
            return AuthenticationResult.Failure("NIC Email provider configuration must supply both username and password when API key is absent.");
        }

        return AuthenticationResult.Success();
    }

    private static NicAuthOptions? ParseAuthOptions(string? extra)
    {
        if (string.IsNullOrWhiteSpace(extra))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(extra);
            var root = document.RootElement;
            var endpoint = root.TryGetProperty("authEndpoint", out var endpointElement) && endpointElement.ValueKind == JsonValueKind.String
                ? endpointElement.GetString()
                : null;
            var username = root.TryGetProperty("username", out var userElement) && userElement.ValueKind == JsonValueKind.String
                ? userElement.GetString()
                : null;
            var password = root.TryGetProperty("password", out var passElement) && passElement.ValueKind == JsonValueKind.String
                ? passElement.GetString()
                : null;

            if (string.IsNullOrWhiteSpace(endpoint) && string.IsNullOrWhiteSpace(username) && string.IsNullOrWhiteSpace(password))
            {
                return null;
            }

            return new NicAuthOptions(endpoint, username, password);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ExtractTokenFromResponse(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(responseBody);
            var root = document.RootElement;
            if (root.TryGetProperty("accessToken", out var accessToken) && accessToken.ValueKind == JsonValueKind.String)
            {
                return accessToken.GetString();
            }

            if (root.TryGetProperty("token", out var token) && token.ValueKind == JsonValueKind.String)
            {
                return token.GetString();
            }

            if (root.TryGetProperty("data", out var dataElement) && dataElement.ValueKind == JsonValueKind.Object)
            {
                if (dataElement.TryGetProperty("accessToken", out var nestedToken) && nestedToken.ValueKind == JsonValueKind.String)
                {
                    return nestedToken.GetString();
                }

                if (dataElement.TryGetProperty("token", out var nestedAltToken) && nestedAltToken.ValueKind == JsonValueKind.String)
                {
                    return nestedAltToken.GetString();
                }
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    private sealed record NicAuthOptions(string? Endpoint, string? Username, string? Password);
}
