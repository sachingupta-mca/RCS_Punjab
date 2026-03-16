using System.Data;
using System.Linq;
using Dapper;
using AuditLoggerService;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Domain.ValueObjects;
using NotificationService.DTOs;
using NotificationService.Repositories.Interfaces;

namespace NotificationService.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly IDbConnection _dbConnection;
    private readonly IAuditLogger _auditLogger;

    public NotificationRepository(IDbConnection dbConnection, IAuditLogger auditLogger)
    {
        _dbConnection = dbConnection;
        _auditLogger = auditLogger;
    }

    public async Task<Guid> InsertAsync(Notification notification, IEnumerable<NotificationRecipient> recipients, CancellationToken cancellationToken)
    {
        var recipientList = recipients.ToList();
        if (notification.Id == Guid.Empty)
        {
            notification.Id = Guid.NewGuid();
        }

        const string insertSmsSql = @"INSERT INTO sms_notifications
            (id, subject, body, template_key, tokens, priority, status, send_at, created_at, created_by, last_provider, retry_count)
            VALUES (@Id, @Subject, @Body, @TemplateKey, CAST(@Tokens AS jsonb), @Priority, @Status, @SendAtUtc, @CreatedAtUtc, @CreatedBy, @LastProvider, @RetryCount);";

        const string insertEmailSql = @"INSERT INTO email_notifications
            (id, subject, body, template_key, tokens, priority, status, send_at, created_at, created_by, last_provider, retry_count)
            VALUES (@Id, @Subject, @Body, @TemplateKey, CAST(@Tokens AS jsonb), @Priority, @Status, @SendAtUtc, @CreatedAtUtc, @CreatedBy, @LastProvider, @RetryCount);";

        const string insertSmsRecipientSql = @"INSERT INTO sms_notification_recipients
            (id, notification_id, address, name, status, created_at)
            VALUES (@Id, @NotificationId, @Address, @Name, @Status, @CreatedAtUtc);";

        const string insertEmailRecipientSql = @"INSERT INTO email_notification_recipients
            (id, notification_id, address, name, status, created_at)
            VALUES (@Id, @NotificationId, @Address, @Name, @Status, @CreatedAtUtc);";

        await EnsureOpenConnectionAsync();
        using (var transaction = _dbConnection.BeginTransaction())
        {
            var parameters = new
            {
                notification.Id,
                notification.Subject,
                notification.Body,
                notification.TemplateKey,
                Tokens = notification.Tokens.RawJson,
                Priority = ToDatabaseEnum(notification.Priority),
                Status = ToDatabaseEnum(notification.Status),
                SendAtUtc = notification.SendAtUtc,
                CreatedAtUtc = notification.CreatedAtUtc,
                notification.CreatedBy,
                notification.LastProvider,
                notification.RetryCount
            };

            switch (notification.Channel)
            {
                case NotificationChannel.Sms:
                    await _dbConnection.ExecuteAsync(insertSmsSql, parameters, transaction);
                    break;
                case NotificationChannel.Email:
                    await _dbConnection.ExecuteAsync(insertEmailSql, parameters, transaction);
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported channel {notification.Channel}");
            }

            foreach (var recipient in recipientList)
            {
                recipient.Id = recipient.Id == Guid.Empty ? Guid.NewGuid() : recipient.Id;
                recipient.NotificationId = notification.Id;
                recipient.CreatedAtUtc = recipient.CreatedAtUtc == default ? DateTime.UtcNow : recipient.CreatedAtUtc;
            }

            var recipientRows = recipientList.Select(r => new
            {
                r.Id,
                NotificationId = notification.Id,
                r.Address,
                r.Name,
                r.Status,
                CreatedAtUtc = r.CreatedAtUtc
            });

            switch (notification.Channel)
            {
                case NotificationChannel.Sms:
                    await _dbConnection.ExecuteAsync(insertSmsRecipientSql, recipientRows, transaction);
                    break;
                case NotificationChannel.Email:
                    await _dbConnection.ExecuteAsync(insertEmailRecipientSql, recipientRows, transaction);
                    break;
            }

            transaction.Commit();
        }

        var tableName = GetNotificationTable(notification.Channel);
        var auditUser = notification.CreatedBy == Guid.Empty ? (Guid?)null : notification.CreatedBy;
        await _auditLogger.LogAsync(tableName, "INSERT", null, BuildAuditNotification(notification), auditUser);

        if (recipientList.Count > 0)
        {
            var recipientTable = GetRecipientTable(notification.Channel);
            foreach (var recipient in recipientList)
            {
                await _auditLogger.LogAsync(recipientTable, "INSERT", null, CloneRecipientForAudit(recipient), auditUser);
            }
        }

        return notification.Id;
    }

    public async Task UpdateStatusAsync(Guid notificationId, NotificationChannel channel, NotificationStatus status, string? provider, int? retryCount, CancellationToken cancellationToken)
    {
        var before = await GetAsync(notificationId, cancellationToken);
        const string smsSql = @"UPDATE sms_notifications
            SET status = @Status,
                last_provider = @LastProvider,
                retry_count = COALESCE(@RetryCount, retry_count),
                updated_at = NOW()
            WHERE id = @NotificationId";

        const string emailSql = @"UPDATE email_notifications
            SET status = @Status,
                last_provider = @LastProvider,
                retry_count = COALESCE(@RetryCount, retry_count),
                updated_at = NOW()
            WHERE id = @NotificationId";

        await EnsureOpenConnectionAsync();
        var sql = channel == NotificationChannel.Sms ? smsSql : emailSql;
        await _dbConnection.ExecuteAsync(sql, new
        {
            NotificationId = notificationId,
            Status = ToDatabaseEnum(status),
            LastProvider = provider,
            RetryCount = retryCount
        });

        var after = await GetAsync(notificationId, cancellationToken);
        var tableName = GetNotificationTable(channel);
        Guid? auditUser = after?.UpdatedBy ?? before?.UpdatedBy ?? before?.CreatedBy;
        await _auditLogger.LogAsync(tableName, "UPDATE", before == null ? null : BuildAuditNotification(before), after == null ? null : BuildAuditNotification(after), auditUser);
    }

    public async Task<Notification?> GetAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        const string smsSql = @"SELECT id, 'sms' AS Channel, subject, body, template_key AS TemplateKey, tokens::text AS Tokens,
                priority, status, send_at AS SendAtUtc, created_at AS CreatedAtUtc, created_by AS CreatedBy,
                updated_at AS UpdatedAtUtc, updated_by AS UpdatedBy, last_provider AS LastProvider, retry_count AS RetryCount
            FROM sms_notifications WHERE id = @NotificationId";

        const string emailSql = @"SELECT id, 'email' AS Channel, subject, body, template_key AS TemplateKey, tokens::text AS Tokens,
                priority, status, send_at AS SendAtUtc, created_at AS CreatedAtUtc, created_by AS CreatedBy,
                updated_at AS UpdatedAtUtc, updated_by AS UpdatedBy, last_provider AS LastProvider, retry_count AS RetryCount
            FROM email_notifications WHERE id = @NotificationId";

        await EnsureOpenConnectionAsync();
        var record = await _dbConnection.QueryFirstOrDefaultAsync<NotificationRecord>(smsSql, new { NotificationId = notificationId });
        if (record is null)
        {
            record = await _dbConnection.QueryFirstOrDefaultAsync<NotificationRecord>(emailSql, new { NotificationId = notificationId });
        }

        return record is null ? null : MapNotification(record);
    }

    public async Task<IEnumerable<NotificationRecipient>> GetRecipientsAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT id, notification_id AS NotificationId, address, name, status, created_at AS CreatedAtUtc
            FROM sms_notification_recipients WHERE notification_id = @NotificationId
            UNION ALL
            SELECT id, notification_id AS NotificationId, address, name, status, created_at AS CreatedAtUtc
            FROM email_notification_recipients WHERE notification_id = @NotificationId";

        await EnsureOpenConnectionAsync();
        return await _dbConnection.QueryAsync<NotificationRecipient>(sql, new { NotificationId = notificationId });
    }

    public async Task<IEnumerable<NotificationLog>> GetLogsAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT * FROM (
                SELECT id, notification_id AS NotificationId, provider, attempt, status_code AS StatusCode,
                    status, error, raw_request AS RequestPayload, raw_response AS ResponsePayload,
                    external_reference AS ExternalReference, created_at AS CreatedAtUtc
                FROM sms_notification_logs WHERE notification_id = @NotificationId
                UNION ALL
                SELECT id, notification_id AS NotificationId, provider, attempt, status_code AS StatusCode,
                    status, error, raw_request AS RequestPayload, raw_response AS ResponsePayload,
                    external_reference AS ExternalReference, created_at AS CreatedAtUtc
                FROM email_notification_logs WHERE notification_id = @NotificationId
            ) logs
            ORDER BY logs.CreatedAtUtc";

        await EnsureOpenConnectionAsync();
        return await _dbConnection.QueryAsync<NotificationLog>(sql, new { NotificationId = notificationId });
    }

    public async Task<PagedResult<Notification>> QueryAsync(NotificationQueryRequest request, CancellationToken cancellationToken)
    {
        var filters = new List<string>();
        var parameters = new DynamicParameters();

        if (request.FromUtc.HasValue)
        {
            filters.Add("notifications.created_at >= @FromUtc");
            parameters.Add("FromUtc", request.FromUtc.Value);
        }

        if (request.ToUtc.HasValue)
        {
            filters.Add("notifications.created_at <= @ToUtc");
            parameters.Add("ToUtc", request.ToUtc.Value);
        }

        if (request.Status.HasValue)
        {
            filters.Add("notifications.status = @Status");
            parameters.Add("Status", ToDatabaseEnum(request.Status.Value));
        }

        if (request.Channel.HasValue)
        {
            filters.Add("notifications.channel = @Channel");
            parameters.Add("Channel", ToDatabaseEnum(request.Channel.Value));
        }

        if (request.Priority.HasValue)
        {
            filters.Add("notifications.priority = @Priority");
            parameters.Add("Priority", ToDatabaseEnum(request.Priority.Value));
        }

        if (!string.IsNullOrWhiteSpace(request.Provider))
        {
            filters.Add("notifications.last_provider = @Provider");
            parameters.Add("Provider", request.Provider);
        }

        var whereClause = filters.Count > 0 ? $"WHERE {string.Join(" AND ", filters)}" : string.Empty;
        var limit = request.PageSize;
        var offset = (Math.Max(request.Page, 1) - 1) * request.PageSize;

        const string unionSql = @"SELECT id, 'sms'::text AS channel, subject, body, template_key AS TemplateKey,
                    tokens::text AS Tokens, priority, status, send_at AS SendAtUtc, created_at AS CreatedAtUtc,
                    created_by AS CreatedBy, updated_at AS UpdatedAtUtc, updated_by AS UpdatedBy,
                    last_provider AS LastProvider, retry_count AS RetryCount
                FROM sms_notifications
                UNION ALL
                SELECT id, 'email'::text AS channel, subject, body, template_key AS TemplateKey,
                    tokens::text AS Tokens, priority, status, send_at AS SendAtUtc, created_at AS CreatedAtUtc,
                    created_by AS CreatedBy, updated_at AS UpdatedAtUtc, updated_by AS UpdatedBy,
                    last_provider AS LastProvider, retry_count AS RetryCount
                FROM email_notifications";

        var pagedSql = $@"SELECT * FROM ({unionSql}) notifications
                {whereClause}
                ORDER BY notifications.created_at DESC
                LIMIT @Limit OFFSET @Offset";

        var countSql = $@"SELECT COUNT(1) FROM ({unionSql}) notifications {whereClause}";

        parameters.Add("Limit", limit);
        parameters.Add("Offset", offset);

        await EnsureOpenConnectionAsync();
        var records = await _dbConnection.QueryAsync<NotificationRecord>(pagedSql, parameters);
        var total = await _dbConnection.ExecuteScalarAsync<long>(countSql, parameters);

        var notifications = records.Select(MapNotification).ToArray();

        return new PagedResult<Notification>
        {
            Items = notifications,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = total
        };
    }

    private static Notification MapNotification(NotificationRecord record)
    {
        return new Notification
        {
            Id = record.Id,
            Channel = ParseEnum<NotificationChannel>(record.Channel),
            Subject = record.Subject,
            Body = record.Body,
            TemplateKey = record.TemplateKey,
            Tokens = NotificationTokens.FromJson(record.Tokens),
            Priority = ParseEnum<NotificationPriority>(record.Priority),
            Status = ParseEnum<NotificationStatus>(record.Status),
            SendAtUtc = record.SendAtUtc,
            CreatedAtUtc = record.CreatedAtUtc,
            CreatedBy = record.CreatedBy,
            UpdatedAtUtc = record.UpdatedAtUtc,
            UpdatedBy = record.UpdatedBy,
            LastProvider = record.LastProvider,
            RetryCount = record.RetryCount
        };
    }

    private static string ToDatabaseEnum(Enum value) => value.ToString().ToLowerInvariant();

    private static TEnum ParseEnum<TEnum>(string value) where TEnum : struct, Enum
    {
        if (Enum.TryParse<TEnum>(value, true, out var result))
        {
            return result;
        }

        throw new InvalidOperationException($"Cannot parse value '{value}' as {typeof(TEnum).Name}");
    }

    private static string GetNotificationTable(NotificationChannel channel) => channel switch
    {
        NotificationChannel.Sms => "sms_notifications",
        NotificationChannel.Email => "email_notifications",
        _ => throw new InvalidOperationException($"Unsupported channel {channel}")
    };

    private static string GetRecipientTable(NotificationChannel channel) => channel switch
    {
        NotificationChannel.Sms => "sms_notification_recipients",
        NotificationChannel.Email => "email_notification_recipients",
        _ => throw new InvalidOperationException($"Unsupported channel {channel}")
    };

    private static object BuildAuditNotification(Notification notification)
    {
        return new
        {
            notification.Id,
            Channel = notification.Channel.ToString(),
            notification.Subject,
            notification.Body,
            notification.TemplateKey,
            Tokens = notification.Tokens.ToString(),
            Priority = notification.Priority.ToString(),
            Status = notification.Status.ToString(),
            notification.SendAtUtc,
            notification.CreatedAtUtc,
            notification.CreatedBy,
            notification.UpdatedAtUtc,
            notification.UpdatedBy,
            notification.LastProvider,
            notification.RetryCount
        };
    }

    private static object CloneRecipientForAudit(NotificationRecipient recipient)
    {
        return new
        {
            recipient.Id,
            recipient.NotificationId,
            recipient.Address,
            recipient.Name,
            recipient.Status,
            recipient.CreatedAtUtc
        };
    }

    private async Task EnsureOpenConnectionAsync()
    {
        if (_dbConnection is System.Data.Common.DbConnection dbConnection && dbConnection.State != ConnectionState.Open)
        {
            await dbConnection.OpenAsync();
        }
    }

    private sealed class NotificationRecord
    {
        public Guid Id { get; set; }
        public string Channel { get; set; } = string.Empty;
        public string? Subject { get; set; }
        public string? Body { get; set; }
        public string? TemplateKey { get; set; }
        public string? Tokens { get; set; }
        public string Priority { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime? SendAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
        public Guid? UpdatedBy { get; set; }
        public string? LastProvider { get; set; }
        public int RetryCount { get; set; }
    }
}
