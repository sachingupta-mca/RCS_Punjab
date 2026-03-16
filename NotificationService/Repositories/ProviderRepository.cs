using System.Data;
using Dapper;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Repositories.Interfaces;

namespace NotificationService.Repositories;

public class ProviderRepository : IProviderRepository
{
    private readonly IDbConnection _dbConnection;

    public ProviderRepository(IDbConnection dbConnection)
    {
        _dbConnection = dbConnection;
    }

    public async Task<IReadOnlyCollection<Provider>> GetProvidersAsync(ProviderType channel, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT id, name, channel, is_enabled AS IsEnabled, ordering as Order
            FROM providers
            WHERE channel = @Channel
            ORDER BY ordering";

        await EnsureOpenConnectionAsync();
        var providers = await _dbConnection.QueryAsync<ProviderRecord>(sql, new { Channel = channel.ToString().ToLowerInvariant() });
        return providers.Select(MapProvider).ToArray();
    }

    public async Task<ProviderConfig?> GetProviderConfigAsync(Guid providerId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT provider_id AS ProviderId, base_url AS BaseUrl, api_key AS ApiKey, secret, timeout_seconds AS TimeoutSeconds,
                rate_per_sec AS RatePerSecond, max_retries AS MaxRetries, extra
            FROM provider_configs WHERE provider_id = @ProviderId";

        await EnsureOpenConnectionAsync();
        return await _dbConnection.QueryFirstOrDefaultAsync<ProviderConfig>(sql, new { ProviderId = providerId });
    }

    public async Task<Provider?> GetProviderByNameAsync(string name, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT id, name, channel, is_enabled AS IsEnabled, ordering as Order
            FROM providers WHERE lower(name) = lower(@Name)";

        await EnsureOpenConnectionAsync();
        var record = await _dbConnection.QueryFirstOrDefaultAsync<ProviderRecord>(sql, new { Name = name });
        return record is null ? null : MapProvider(record);
    }

    private static Provider MapProvider(ProviderRecord record)
    {
        return new Provider
        {
            Id = record.Id,
            Name = record.Name,
            Channel = Enum.TryParse<ProviderType>(record.Channel, true, out var channel) ? channel : ProviderType.Sms,
            IsEnabled = record.IsEnabled,
            Order = record.Order
        };
    }

    private async Task EnsureOpenConnectionAsync()
    {
        if (_dbConnection is System.Data.Common.DbConnection dbConnection && dbConnection.State != ConnectionState.Open)
        {
            await dbConnection.OpenAsync();
        }
    }

    private sealed class ProviderRecord
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Channel { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }
        public int Order { get; set; }
    }
}
