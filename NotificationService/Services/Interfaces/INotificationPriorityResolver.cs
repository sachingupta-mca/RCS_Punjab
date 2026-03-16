using NotificationService.Domain.Enums;
using NotificationService.DTOs;

namespace NotificationService.Services.Interfaces;

public interface INotificationPriorityResolver
{
    NotificationPriority Resolve(SendNotificationRequest request);
}
