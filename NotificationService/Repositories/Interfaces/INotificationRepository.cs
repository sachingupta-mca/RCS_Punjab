using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.DTOs;

namespace NotificationService.Repositories.Interfaces;

public interface INotificationRepository
{
    Task<Guid> InsertAsync(Notification notification, IEnumerable<NotificationRecipient> recipients, CancellationToken cancellationToken);
    Task UpdateStatusAsync(Guid notificationId, NotificationChannel channel, NotificationStatus status, string? provider, int? retryCount, CancellationToken cancellationToken);
    Task<Notification?> GetAsync(Guid notificationId, CancellationToken cancellationToken);
    Task<IEnumerable<NotificationRecipient>> GetRecipientsAsync(Guid notificationId, CancellationToken cancellationToken);
    Task<IEnumerable<NotificationLog>> GetLogsAsync(Guid notificationId, CancellationToken cancellationToken);
    Task<PagedResult<Notification>> QueryAsync(NotificationQueryRequest request, CancellationToken cancellationToken);
}
