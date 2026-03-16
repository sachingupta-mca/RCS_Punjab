using System.Data;
using Dapper;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Repositories.Interfaces;

namespace NotificationService.Repositories;

public class TemplateRepository : ITemplateRepository
{
    private readonly IDbConnection _dbConnection;

    public TemplateRepository(IDbConnection dbConnection)
    {
        _dbConnection = dbConnection;
    }

    public async Task<Template?> GetTemplateAsync(string key, NotificationChannel channel, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT id, key, channel, subject, body, locale, created_at AS CreatedAtUtc, updated_at AS UpdatedAtUtc
            FROM templates
            WHERE key = @Key AND channel = @Channel";

        await EnsureOpenConnectionAsync();
        return await _dbConnection.QueryFirstOrDefaultAsync<Template>(sql, new
        {
            Key = key,
            Channel = channel.ToString().ToLowerInvariant()
        });
    }

    public async Task<IEnumerable<Template>> ListAsync(NotificationChannel? channel, CancellationToken cancellationToken)
    {
        const string baseSql = @"SELECT id, key, channel, subject, body, locale, created_at AS CreatedAtUtc, updated_at AS UpdatedAtUtc
            FROM templates";

        string sql = baseSql;
        object? parameters = null;

        if (channel.HasValue)
        {
            sql += " WHERE channel = @Channel";
            parameters = new { Channel = channel.Value.ToString().ToLowerInvariant() };
        }

        sql += " ORDER BY key";

        await EnsureOpenConnectionAsync();
        return await _dbConnection.QueryAsync<Template>(sql, parameters);
    }

    private async Task EnsureOpenConnectionAsync()
    {
        if (_dbConnection is System.Data.Common.DbConnection dbConnection && dbConnection.State != ConnectionState.Open)
        {
            await dbConnection.OpenAsync();
        }
    }
}
