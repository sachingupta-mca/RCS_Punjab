using NotificationService.Domain.Enums;
using NotificationService.DTOs;
using NotificationService.Services.Interfaces;

namespace NotificationService.Services;

public class NotificationPriorityResolver : INotificationPriorityResolver
{
    public NotificationPriority Resolve(SendNotificationRequest request)
    {
        if (request.ProviderOverride?.Contains("otp", StringComparison.OrdinalIgnoreCase) == true)
        {
            return NotificationPriority.High;
        }

        if (request.TemplateKey?.Contains("otp", StringComparison.OrdinalIgnoreCase) == true)
        {
            return NotificationPriority.High;
        }

        return request.Priority ?? NotificationPriority.Normal;
    }
}
