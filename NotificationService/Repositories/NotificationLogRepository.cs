using System.Data;
using Dapper;
using AuditLoggerService;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Repositories.Interfaces;

namespace NotificationService.Repositories;

public class NotificationLogRepository : INotificationLogRepository
{
    private readonly IDbConnection _dbConnection;
    private readonly IAuditLogger _auditLogger;

    public NotificationLogRepository(IDbConnection dbConnection, IAuditLogger auditLogger)
    {
        _dbConnection = dbConnection;
        _auditLogger = auditLogger;
    }

    public async Task InsertAsync(NotificationChannel channel, NotificationLog log, CancellationToken cancellationToken)
    {
        if (log.Id == Guid.Empty)
        {
            log.Id = Guid.NewGuid();
        }

        var sql = channel switch
        {
            NotificationChannel.Sms => @"INSERT INTO sms_notification_logs
                (id, notification_id, provider, attempt, status_code, status, error, raw_request, raw_response, external_reference, created_at)
                VALUES (@Id, @NotificationId, @Provider, @Attempt, @StatusCode, @Status, @Error, @RequestPayload, @ResponsePayload, @ExternalReference, @CreatedAtUtc);",
            NotificationChannel.Email => @"INSERT INTO email_notification_logs
                (id, notification_id, provider, attempt, status_code, status, error, raw_request, raw_response, external_reference, created_at)
                VALUES (@Id, @NotificationId, @Provider, @Attempt, @StatusCode, @Status, @Error, @RequestPayload, @ResponsePayload, @ExternalReference, @CreatedAtUtc);",
            _ => throw new InvalidOperationException($"Unsupported channel {channel}")
        };

        log.CreatedAtUtc = log.CreatedAtUtc == default ? DateTime.UtcNow : log.CreatedAtUtc;

        await EnsureOpenConnectionAsync();
        await _dbConnection.ExecuteAsync(sql, new
        {
            log.Id,
            log.NotificationId,
            log.Provider,
            log.Attempt,
            log.StatusCode,
            Status = log.Status,
            log.Error,
            RequestPayload = log.RequestPayload,
            ResponsePayload = log.ResponsePayload,
            log.ExternalReference,
            CreatedAtUtc = log.CreatedAtUtc
        });

        var tableName = channel == NotificationChannel.Sms
            ? "sms_notification_logs"
            : "email_notification_logs";

        await _auditLogger.LogAsync(tableName, "INSERT", null, new
        {
            log.Id,
            log.NotificationId,
            log.Provider,
            log.Attempt,
            log.StatusCode,
            log.Status,
            log.Error,
            log.RequestPayload,
            log.ResponsePayload,
            log.ExternalReference,
            log.CreatedAtUtc
        }, null);
    }

    private async Task EnsureOpenConnectionAsync()
    {
        if (_dbConnection is System.Data.Common.DbConnection dbConnection && dbConnection.State != ConnectionState.Open)
        {
            await dbConnection.OpenAsync();
        }
    }
}
