using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Repositories.Interfaces;

public interface INotificationLogRepository
{
    Task InsertAsync(NotificationChannel channel, NotificationLog log, CancellationToken cancellationToken);
}
