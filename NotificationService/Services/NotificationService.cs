using System.Security.Claims;
using AutoMapper;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.Domain.ValueObjects;
using NotificationService.DTOs;
using NotificationService.Repositories.Interfaces;
using NotificationService.Queues;
using NotificationService.Services.Interfaces;

namespace NotificationService.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationPriorityResolver _priorityResolver;
    private readonly IProviderFactory _providerFactory;
    private readonly ITemplateRepository _templateRepository;
    private readonly INotificationQueue _notificationQueue;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        INotificationRepository notificationRepository,
        INotificationPriorityResolver priorityResolver,
        IProviderFactory providerFactory,
        ITemplateRepository templateRepository,
        INotificationQueue notificationQueue,
        IHttpContextAccessor httpContextAccessor,
        IMapper mapper,
        ILogger<NotificationService> logger)
    {
        _notificationRepository = notificationRepository;
        _priorityResolver = priorityResolver;
        _providerFactory = providerFactory;
        _templateRepository = templateRepository;
        _notificationQueue = notificationQueue;
        _httpContextAccessor = httpContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<NotificationResponse> SendAsync(SendNotificationRequest request, CancellationToken cancellationToken)
    {
        var priority = _priorityResolver.Resolve(request);

        var subjectAndBody = await ResolveTemplateAsync(request, cancellationToken);
        var notification = BuildNotification(request, subjectAndBody.Subject, subjectAndBody.Body, priority, NotificationStatus.Pending, null);
        var recipients = BuildRecipients(request);

        await _notificationRepository.InsertAsync(notification, recipients, cancellationToken);

        _notificationQueue.Enqueue(new NotificationQueueItem
        {
            Notification = notification,
            Recipients = recipients.ToArray()
        });

        return new NotificationResponse
        {
            NotificationId = notification.Id,
            Priority = notification.Priority,
            Status = notification.Status,
            SendAtUtc = notification.SendAtUtc
        };
    }

    public async Task<NotificationResponse> ScheduleAsync(ScheduleNotificationRequest request, CancellationToken cancellationToken)
    {
        var priority = request.Priority ?? NotificationPriority.Normal;
        var subjectAndBody = await ResolveTemplateAsync(request, cancellationToken);
        var notification = BuildNotification(request, subjectAndBody.Subject, subjectAndBody.Body, priority, NotificationStatus.Scheduled, request.SendAtUtc);
        var recipients = BuildRecipients(request);

        await _notificationRepository.InsertAsync(notification, recipients, cancellationToken);

        _notificationQueue.Enqueue(new NotificationQueueItem
        {
            Notification = notification,
            Recipients = recipients.ToArray(),
            DeferUntilUtc = request.SendAtUtc
        });

        return new NotificationResponse
        {
            NotificationId = notification.Id,
            Priority = notification.Priority,
            Status = notification.Status,
            SendAtUtc = notification.SendAtUtc
        };
    }

    public async Task RetryAsync(Guid notificationId, string? providerOverride, CancellationToken cancellationToken)
    {
        var notification = await _notificationRepository.GetAsync(notificationId, cancellationToken);
        if (notification is null)
        {
            throw new InvalidOperationException($"Notification {notificationId} not found");
        }

        var recipients = await _notificationRepository.GetRecipientsAsync(notificationId, cancellationToken);
        notification.Status = NotificationStatus.Pending;
        notification.LastProvider = providerOverride;
        notification.RetryCount += 1;

        await _notificationRepository.UpdateStatusAsync(notificationId, notification.Channel, notification.Status, providerOverride, notification.RetryCount, cancellationToken);

        _notificationQueue.Enqueue(new NotificationQueueItem
        {
            Notification = notification,
            Recipients = recipients.ToArray()
        });
    }

    public async Task<NotificationDetailResponse?> GetAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        var notification = await _notificationRepository.GetAsync(notificationId, cancellationToken);
        if (notification is null)
        {
            return null;
        }

        var recipients = await _notificationRepository.GetRecipientsAsync(notificationId, cancellationToken);
        var logs = await _notificationRepository.GetLogsAsync(notificationId, cancellationToken);

        return new NotificationDetailResponse
        {
            NotificationId = notification.Id,
            Channel = notification.Channel,
            Status = notification.Status,
            Priority = notification.Priority,
            Subject = notification.Subject,
            Body = notification.Body,
            TemplateKey = notification.TemplateKey,
            SendAtUtc = notification.SendAtUtc,
            CreatedAtUtc = notification.CreatedAtUtc,
            Recipients = recipients.Select(r => _mapper.Map<NotificationRecipientDto>(r)).ToArray(),
            Logs = logs.Select(l => _mapper.Map<NotificationLogDto>(l)).ToArray()
        };
    }

    public async Task<PagedResult<NotificationResponse>> QueryAsync(NotificationQueryRequest request, CancellationToken cancellationToken)
    {
        var paged = await _notificationRepository.QueryAsync(request, cancellationToken);

        return new PagedResult<NotificationResponse>
        {
            Items = paged.Items.Select(n => new NotificationResponse
            {
                NotificationId = n.Id,
                Priority = n.Priority,
                Status = n.Status,
                SendAtUtc = n.SendAtUtc
            }).ToArray(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    private async Task<(string? Subject, string? Body)> ResolveTemplateAsync(SendNotificationRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.TemplateKey))
        {
            return (request.Subject, request.Body);
        }

        var template = await _templateRepository.GetTemplateAsync(request.TemplateKey, request.Channel, cancellationToken);
        if (template is null)
        {
            _logger.LogWarning("Template {TemplateKey} not found for channel {Channel}", request.TemplateKey, request.Channel);
            return (request.Subject, request.Body);
        }

        var subject = request.Subject ?? template.Subject;
        var body = request.Body ?? template.Body;
        return (subject, body);
    }

    private Notification BuildNotification(SendNotificationRequest request, string? subject, string? body, NotificationPriority priority, NotificationStatus status, DateTime? sendAtUtc)
    {
        return new Notification
        {
            Id = Guid.NewGuid(),
            Channel = request.Channel,
            Subject = subject,
            Body = body,
            TemplateKey = request.TemplateKey,
            Tokens = NotificationTokens.FromDictionary(request.Tokens ?? new Dictionary<string, string>()),
            Priority = priority,
            Status = status,
            SendAtUtc = sendAtUtc,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedBy = GetCurrentUserId(),
            RetryCount = 0
        };
    }

    private List<NotificationRecipient> BuildRecipients(SendNotificationRequest request)
    {
        return request.Recipients
            .Select(r => new NotificationRecipient
            {
                Address = r.Address,
                Name = r.Name,
                Status = "Pending"
            })
            .ToList();
    }

    private Guid GetCurrentUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userIdClaim = user?.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim is null)
        {
            return Guid.Empty;
        }

        return Guid.TryParse(userIdClaim.Value, out var userId) ? userId : Guid.Empty;
    }
}
