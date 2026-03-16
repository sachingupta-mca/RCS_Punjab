using NotificationService.Domain.Enums;

namespace NotificationService.Queues;

public class InMemoryPriorityQueue : INotificationQueue
{
    private readonly object _sync = new();
    private readonly Dictionary<NotificationPriority, Queue<NotificationQueueItem>> _lanes = new()
    {
        { NotificationPriority.High, new Queue<NotificationQueueItem>() },
        { NotificationPriority.Normal, new Queue<NotificationQueueItem>() },
        { NotificationPriority.Low, new Queue<NotificationQueueItem>() }
    };

    private readonly List<NotificationQueueItem> _scheduled = new();

    public void Enqueue(NotificationQueueItem item)
    {
        lock (_sync)
        {
            if (item.DeferUntilUtc.HasValue && item.DeferUntilUtc.Value > DateTime.UtcNow)
            {
                _scheduled.Add(item);
                _scheduled.Sort((a, b) => Nullable.Compare(a.DeferUntilUtc, b.DeferUntilUtc));
                return;
            }

            _lanes[item.Priority].Enqueue(item);
        }
    }

    public bool TryDequeue(out NotificationQueueItem? item, CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            PromoteScheduled();

            foreach (var lane in new[] { NotificationPriority.High, NotificationPriority.Normal, NotificationPriority.Low })
            {
                if (_lanes[lane].Count > 0)
                {
                    item = _lanes[lane].Dequeue();
                    return true;
                }
            }
        }

        item = null;
        return false;
    }

    public IReadOnlyCollection<NotificationQueueItem> PeekScheduled(DateTime utcNow)
    {
        lock (_sync)
        {
            return _scheduled
                .Where(item => item.DeferUntilUtc.HasValue && item.DeferUntilUtc.Value <= utcNow)
                .ToArray();
        }
    }

    private void PromoteScheduled()
    {
        var utcNow = DateTime.UtcNow;
        for (int i = _scheduled.Count - 1; i >= 0; i--)
        {
            var item = _scheduled[i];
            if (item.DeferUntilUtc.HasValue && item.DeferUntilUtc.Value <= utcNow)
            {
                _lanes[item.Priority].Enqueue(item);
                _scheduled.RemoveAt(i);
            }
        }
    }
}
