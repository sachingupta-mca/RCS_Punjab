namespace NotificationService.Queues;

public interface INotificationQueue
{
    void Enqueue(NotificationQueueItem item);
    bool TryDequeue(out NotificationQueueItem? item, CancellationToken cancellationToken);
    IReadOnlyCollection<NotificationQueueItem> PeekScheduled(DateTime utcNow);
}
