using NotificationService.DTOs;

namespace NotificationService.Services.Interfaces;

public interface INotificationService
{
    Task<NotificationResponse> SendAsync(SendNotificationRequest request, CancellationToken cancellationToken);
    Task<NotificationResponse> ScheduleAsync(ScheduleNotificationRequest request, CancellationToken cancellationToken);
    Task RetryAsync(Guid notificationId, string? providerOverride, CancellationToken cancellationToken);
    Task<NotificationDetailResponse?> GetAsync(Guid notificationId, CancellationToken cancellationToken);
    Task<PagedResult<NotificationResponse>> QueryAsync(NotificationQueryRequest request, CancellationToken cancellationToken);
}
