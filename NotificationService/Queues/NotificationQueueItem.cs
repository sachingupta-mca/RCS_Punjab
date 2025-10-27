using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Queues;

public class NotificationQueueItem
{
    public Notification Notification { get; init; } = default!;
    public IReadOnlyCollection<NotificationRecipient> Recipients { get; init; } = Array.Empty<NotificationRecipient>();
    public NotificationPriority Priority => Notification.Priority;
    public DateTime? DeferUntilUtc { get; init; }
    public DateTime EnqueuedAtUtc { get; init; } = DateTime.UtcNow;
}
