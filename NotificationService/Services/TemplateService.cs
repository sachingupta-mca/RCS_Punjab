using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Repositories.Interfaces;
using NotificationService.Services.Interfaces;

namespace NotificationService.Services;

public class TemplateService : ITemplateService
{
    private readonly ITemplateRepository _templateRepository;

    public TemplateService(ITemplateRepository templateRepository)
    {
        _templateRepository = templateRepository;
    }

    public Task<IEnumerable<Template>> GetTemplatesAsync(NotificationChannel? channel, CancellationToken cancellationToken)
    {
        return _templateRepository.ListAsync(channel, cancellationToken);
    }

    public Task<Template?> GetTemplateAsync(string key, NotificationChannel channel, CancellationToken cancellationToken)
    {
        return _templateRepository.GetTemplateAsync(key, channel, cancellationToken);
    }
}
