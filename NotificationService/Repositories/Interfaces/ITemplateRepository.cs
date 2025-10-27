using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Repositories.Interfaces;

public interface ITemplateRepository
{
    Task<Template?> GetTemplateAsync(string key, NotificationChannel channel, CancellationToken cancellationToken);
    Task<IEnumerable<Template>> ListAsync(NotificationChannel? channel, CancellationToken cancellationToken);
}
