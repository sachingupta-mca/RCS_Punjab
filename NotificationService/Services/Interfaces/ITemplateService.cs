using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Services.Interfaces;

public interface ITemplateService
{
    Task<IEnumerable<Template>> GetTemplatesAsync(NotificationChannel? channel, CancellationToken cancellationToken);

    Task<Template?> GetTemplateAsync(string key, NotificationChannel channel, CancellationToken cancellationToken);
}
