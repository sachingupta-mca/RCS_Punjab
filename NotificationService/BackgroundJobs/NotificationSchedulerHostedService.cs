using Microsoft.Extensions.Options;
using NotificationService.Configuration;
using NotificationService.Domain.Enums;
using NotificationService.Infrastructure.Providers;
using NotificationService.Repositories.Interfaces;
using NotificationService.Queues;
using NotificationService.Services.Interfaces;

namespace NotificationService.BackgroundJobs;

public class NotificationSchedulerHostedService : BackgroundService
{
    private readonly INotificationQueue _notificationQueue;
    private readonly IProviderFactory _providerFactory;
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationLogRepository _notificationLogRepository;
    private readonly NotificationSchedulerOptions _options;
    private readonly ILogger<NotificationSchedulerHostedService> _logger;

    public NotificationSchedulerHostedService(
        INotificationQueue notificationQueue,
        IProviderFactory providerFactory,
        INotificationRepository notificationRepository,
        INotificationLogRepository notificationLogRepository,
        IOptions<NotificationSchedulerOptions> options,
        ILogger<NotificationSchedulerHostedService> logger)
    {
        _notificationQueue = notificationQueue;
        _providerFactory = providerFactory;
        _notificationRepository = notificationRepository;
        _notificationLogRepository = notificationLogRepository;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Notification scheduler started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var processed = await ProcessBatchAsync(stoppingToken);
                if (!processed)
                {
                    await Task.Delay(TimeSpan.FromSeconds(_options.PollingIntervalSeconds), stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                // ignore cancellation
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while processing notification queue");
                await Task.Delay(TimeSpan.FromSeconds(_options.PollingIntervalSeconds), stoppingToken);
            }
        }

        _logger.LogInformation("Notification scheduler stopped");
    }

    private async Task<bool> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        var hasWork = false;

        for (var i = 0; i < _options.BatchSize; i++)
        {
            if (!_notificationQueue.TryDequeue(out var item, cancellationToken) || item is null)
            {
                break;
            }

            hasWork = true;
            await ProcessItemAsync(item, cancellationToken);
        }

        return hasWork;
    }

    private async Task ProcessItemAsync(NotificationQueueItem item, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing notification {NotificationId} with priority {Priority}", item.Notification.Id, item.Notification.Priority);

        var providers = await _providerFactory.GetProvidersAsync(item.Notification.Channel, item.Notification.LastProvider, cancellationToken);
        if (providers.Count == 0)
        {
            _logger.LogWarning("No providers available for notification {NotificationId}", item.Notification.Id);
            await _notificationRepository.UpdateStatusAsync(item.Notification.Id, item.Notification.Channel, NotificationStatus.Failed, null, item.Notification.RetryCount, cancellationToken);
            return;
        }

        ProviderResult? lastResult = null;
        string? lastProvider = null;
        var attempt = 0;

        foreach (var provider in providers)
        {
            attempt++;
            _logger.LogInformation("Attempt {Attempt} with provider {Provider} for notification {NotificationId}", attempt, provider.Name, item.Notification.Id);

            var result = await provider.SendAsync(item.Notification, item.Recipients, cancellationToken);
            lastResult = result;
            lastProvider = provider.Name;

            await _notificationLogRepository.InsertAsync(item.Notification.Channel, new Domain.Entities.NotificationLog
            {
                NotificationId = item.Notification.Id,
                Provider = provider.Name,
                Attempt = attempt,
                StatusCode = result.StatusCode,
                Status = result.Success ? "Success" : "Failure",
                Error = result.Error,
                ExternalReference = result.ExternalReference,
                RequestPayload = result.RawRequest,
                ResponsePayload = result.RawResponse
            }, cancellationToken);

            if (result.Success)
            {
                await _notificationRepository.UpdateStatusAsync(item.Notification.Id, item.Notification.Channel, NotificationStatus.Sent, provider.Name, item.Notification.RetryCount, cancellationToken);
                return;
            }
        }

        _logger.LogWarning("Notification {NotificationId} failed after {Attempts} attempts", item.Notification.Id, attempt);
        await _notificationRepository.UpdateStatusAsync(item.Notification.Id, item.Notification.Channel, NotificationStatus.Failed, lastProvider, item.Notification.RetryCount, cancellationToken);
    }
}
