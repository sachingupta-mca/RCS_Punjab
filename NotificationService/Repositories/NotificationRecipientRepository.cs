using System.Data;
using Dapper;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Repositories.Interfaces;

namespace NotificationService.Repositories;

public class NotificationRecipientRepository : INotificationRecipientRepository
{
    private readonly IDbConnection _dbConnection;

    public NotificationRecipientRepository(IDbConnection dbConnection)
    {
        _dbConnection = dbConnection;
    }

    public async Task BulkInsertAsync(NotificationChannel channel, IEnumerable<NotificationRecipient> recipients, CancellationToken cancellationToken)
    {
        var sql = channel switch
        {
            NotificationChannel.Sms => @"INSERT INTO sms_notification_recipients
                (id, notification_id, address, name, status, created_at)
                VALUES (@Id, @NotificationId, @Address, @Name, @Status, @CreatedAtUtc);",
            NotificationChannel.Email => @"INSERT INTO email_notification_recipients
                (id, notification_id, address, name, status, created_at)
                VALUES (@Id, @NotificationId, @Address, @Name, @Status, @CreatedAtUtc);",
            _ => throw new InvalidOperationException($"Unsupported channel {channel}")
        };

        foreach (var recipient in recipients)
        {
            recipient.Id = recipient.Id == Guid.Empty ? Guid.NewGuid() : recipient.Id;
            recipient.CreatedAtUtc = recipient.CreatedAtUtc == default ? DateTime.UtcNow : recipient.CreatedAtUtc;
        }

        await EnsureOpenConnectionAsync();
        await _dbConnection.ExecuteAsync(sql, recipients.Select(r => new
        {
            r.Id,
            r.NotificationId,
            r.Address,
            r.Name,
            r.Status,
            CreatedAtUtc = r.CreatedAtUtc
        }));
    }

    public async Task UpdateStatusAsync(NotificationChannel channel, Guid notificationId, IEnumerable<string> recipientAddresses, string status, CancellationToken cancellationToken)
    {
        var sql = channel switch
        {
            NotificationChannel.Sms => @"UPDATE sms_notification_recipients
                SET status = @Status
                WHERE notification_id = @NotificationId AND address = ANY(@Addresses);",
            NotificationChannel.Email => @"UPDATE email_notification_recipients
                SET status = @Status
                WHERE notification_id = @NotificationId AND address = ANY(@Addresses);",
            _ => throw new InvalidOperationException($"Unsupported channel {channel}")
        };

        await EnsureOpenConnectionAsync();
        await _dbConnection.ExecuteAsync(sql, new
        {
            NotificationId = notificationId,
            Status = status,
            Addresses = recipientAddresses.ToArray()
        });
    }

    private async Task EnsureOpenConnectionAsync()
    {
        if (_dbConnection is System.Data.Common.DbConnection dbConnection && dbConnection.State != ConnectionState.Open)
        {
            await dbConnection.OpenAsync();
        }
    }
}
