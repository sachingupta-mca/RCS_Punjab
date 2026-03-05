using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Repositories.Interfaces;

public interface INotificationRecipientRepository
{
    Task BulkInsertAsync(NotificationChannel channel, IEnumerable<NotificationRecipient> recipients, CancellationToken cancellationToken);
    Task UpdateStatusAsync(NotificationChannel channel, Guid notificationId, IEnumerable<string> recipientAddresses, string status, CancellationToken cancellationToken);
}
