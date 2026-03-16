using NotificationService.Domain.Entities;

namespace NotificationService.Infrastructure.Providers;

public interface INotificationProvider
{
    string Name { get; }
    Task<ProviderResult> SendAsync(Notification notification, IEnumerable<NotificationRecipient> recipients, CancellationToken cancellationToken);
}
