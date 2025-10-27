using Dapper;
using NotificationService.Domain.Enums;
using NotificationService.Domain.ValueObjects;
using System.Data;
using System.Data.Common;

namespace NotificationService.Data.Seed;

public static class NotificationDataSeeder
{
    public static async Task SeedAsync(IDbConnection connection)
    {
        await EnsureOpenConnectionAsync(connection);

        await EnsureProvidersAsync(connection);
        await EnsureTemplatesAsync(connection);
        await EnsureSampleNotificationsAsync(connection);
    }

    private static async Task EnsureProvidersAsync(IDbConnection connection)
    {
        const string providerExistsSql = "SELECT COUNT(1) FROM providers WHERE name = @Name";
        const string insertProviderSql = @"INSERT INTO providers (id, name, channel, is_enabled, ordering, created_at)
            VALUES (@Id, @Name, @Channel, @IsEnabled, @Ordering, NOW())";

        var providers = new[]
        {
            new { Id = Guid.Parse("33333333-3333-3333-3333-333333333331"), Name = "NicSmsProvider", Channel = "sms", IsEnabled = true, Ordering = 1 },
            new { Id = Guid.Parse("33333333-3333-3333-3333-333333333332"), Name = "PrivateSmsProvider", Channel = "sms", IsEnabled = true, Ordering = 2 },
            new { Id = Guid.Parse("33333333-3333-3333-3333-333333333333"), Name = "NicEmailProvider", Channel = "email", IsEnabled = true, Ordering = 1 },
            new { Id = Guid.Parse("33333333-3333-3333-3333-333333333334"), Name = "PrivateEmailProvider", Channel = "email", IsEnabled = true, Ordering = 2 }
        };

        foreach (var provider in providers)
        {
            var exists = await connection.ExecuteScalarAsync<long>(providerExistsSql, new { provider.Name });
            if (exists == 0)
            {
                await connection.ExecuteAsync(insertProviderSql, new
                {
                    provider.Id,
                    provider.Name,
                    provider.Channel,
                    provider.IsEnabled,
                    provider.Ordering
                });
            }
        }

        const string insertConfigSql = @"INSERT INTO provider_configs (provider_id, base_url, api_key, secret, timeout_seconds, rate_per_sec, max_retries)
            VALUES (@ProviderId, @BaseUrl, @ApiKey, @Secret, @TimeoutSeconds, @RatePerSec, @MaxRetries)
            ON CONFLICT (provider_id) DO UPDATE SET base_url = EXCLUDED.base_url, api_key = EXCLUDED.api_key, secret = EXCLUDED.secret, timeout_seconds = EXCLUDED.timeout_seconds, rate_per_sec = EXCLUDED.rate_per_sec, max_retries = EXCLUDED.max_retries";

        await connection.ExecuteAsync(insertConfigSql, new
        {
            ProviderId = Guid.Parse("33333333-3333-3333-3333-333333333331"),
            BaseUrl = "https://localhost:6001/sms/primary",
            ApiKey = "nic-sms-key",
            Secret = (string?)null,
            TimeoutSeconds = 10,
            RatePerSec = 5,
            MaxRetries = 3
        });

        await connection.ExecuteAsync(insertConfigSql, new
        {
            ProviderId = Guid.Parse("33333333-3333-3333-3333-333333333332"),
            BaseUrl = "https://localhost:6001/sms/fallback",
            ApiKey = "private-sms-key",
            Secret = (string?)null,
            TimeoutSeconds = 10,
            RatePerSec = 5,
            MaxRetries = 3
        });

        await connection.ExecuteAsync(insertConfigSql, new
        {
            ProviderId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            BaseUrl = "https://localhost:6001/email/primary",
            ApiKey = "nic-email-key",
            Secret = (string?)null,
            TimeoutSeconds = 15,
            RatePerSec = 2,
            MaxRetries = 3
        });

        await connection.ExecuteAsync(insertConfigSql, new
        {
            ProviderId = Guid.Parse("33333333-3333-3333-3333-333333333334"),
            BaseUrl = "https://localhost:6001/email/fallback",
            ApiKey = "private-email-key",
            Secret = (string?)null,
            TimeoutSeconds = 15,
            RatePerSec = 2,
            MaxRetries = 3
        });
    }

    private static async Task EnsureTemplatesAsync(IDbConnection connection)
    {
        const string templateExistsSql = "SELECT COUNT(1) FROM templates WHERE key = @Key AND channel = @Channel";
        const string insertTemplateSql = @"INSERT INTO templates (id, key, channel, subject, body, locale, created_at)
            VALUES (@Id, @Key, @Channel, @Subject, @Body, @Locale, NOW())";

        var templates = new[]
        {
            new
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444441"),
                Key = "otp_sms",
                Channel = "sms",
                Subject = (string?)null,
                Body = "Your OTP code is {{otp}}. It expires in 5 minutes.",
                Locale = "en-IN"
            },
            new
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444442"),
                Key = "welcome_email",
                Channel = "email",
                Subject = (string?)"Welcome to Online Petition System",
                Body = "<p>Hello {{name}},</p><p>Welcome onboard!</p>",
                Locale = "en-IN"
            },
            new
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444443"),
                Key = "otp_email",
                Channel = "email",
                Subject = (string?)"Your OTP code",
                Body = "<p>Your OTP is <strong>{{otp}}</strong>.</p>",
                Locale = "en-IN"
            }
        };

        foreach (var template in templates)
        {
            var exists = await connection.ExecuteScalarAsync<long>(templateExistsSql, new { template.Key, template.Channel });
            if (exists == 0)
            {
                await connection.ExecuteAsync(insertTemplateSql, template);
            }
        }
    }

    private static async Task EnsureSampleNotificationsAsync(IDbConnection connection)
    {
        const string notificationExistsSql = "SELECT COUNT(1) FROM sms_notifications WHERE id = @Id";
        const string insertNotificationSql = @"INSERT INTO sms_notifications (id, subject, body, template_key, tokens, priority, status, send_at, created_at, created_by, retry_count)
            VALUES (@Id, @Subject, @Body, @TemplateKey, CAST(@Tokens AS jsonb), @Priority, @Status, @SendAt, @CreatedAt, @CreatedBy, @RetryCount)";

        const string insertRecipientSql = @"INSERT INTO sms_notification_recipients (id, notification_id, address, name, status, created_at)
            VALUES (@Id, @NotificationId, @Address, @Name, @Status, @CreatedAt)";

        var sampleNotificationId = Guid.Parse("55555555-5555-5555-5555-555555555551");
        var exists = await connection.ExecuteScalarAsync<long>(notificationExistsSql, new { Id = sampleNotificationId });
        if (exists == 0)
        {
            var tokensJson = NotificationTokens.FromDictionary(new Dictionary<string, string> { { "otp", "123456" } }).RawJson;

            await connection.ExecuteAsync(insertNotificationSql, new
            {
                Id = sampleNotificationId,
                Subject = (string?)null,
                Body = "Your OTP code is 123456",
                TemplateKey = (string?)null,
                Tokens = tokensJson,
                Priority = NotificationPriority.High.ToString().ToLowerInvariant(),
                Status = NotificationStatus.Sent.ToString().ToLowerInvariant(),
                SendAt = (DateTime?)null,
                CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                CreatedBy = Guid.Empty,
                RetryCount = 0
            });

            await connection.ExecuteAsync(insertRecipientSql, new
            {
                Id = Guid.NewGuid(),
                NotificationId = sampleNotificationId,
                Address = "+919876543210",
                Name = "Demo User",
                Status = "sent",
                CreatedAt = DateTime.UtcNow.AddMinutes(-10)
            });
        }
    }

    private static async Task EnsureOpenConnectionAsync(IDbConnection connection)
    {
        if (connection is DbConnection dbConnection && dbConnection.State != ConnectionState.Open)
        {
            await dbConnection.OpenAsync();
        }
    }
}
