using Authorization.Common.Authorization;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Domain.Enums;
using NotificationService.DTOs;
using NotificationService.Services.Interfaces;

namespace NotificationService.Controllers;

[ApiController]
[Route("api/email-notifications")]
[Authorize]
public class EmailNotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly IValidator<SendNotificationRequest> _sendValidator;
    private readonly IValidator<ScheduleNotificationRequest> _scheduleValidator;

    public EmailNotificationsController(
        INotificationService notificationService,
        IValidator<SendNotificationRequest> sendValidator,
        IValidator<ScheduleNotificationRequest> scheduleValidator)
    {
        _notificationService = notificationService;
        _sendValidator = sendValidator;
        _scheduleValidator = scheduleValidator;
    }

    [HttpPost("send")]
    [Authorize(Policy = AppPermissions.UserManagementManageEmailNotifications)]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Send([FromBody] EmailSendNotificationRequest request, CancellationToken cancellationToken)
    {
        var internalRequest = ToSendRequest(request);
        await _sendValidator.ValidateAndThrowAsync(internalRequest, cancellationToken);

        var response = await _notificationService.SendAsync(internalRequest, cancellationToken);
        return AcceptedAtAction(nameof(GetById), new { id = response.NotificationId }, response);
    }

    [HttpPost("schedule")]
    [Authorize(Policy = AppPermissions.UserManagementManageEmailNotifications)]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Schedule([FromBody] EmailScheduleNotificationRequest request, CancellationToken cancellationToken)
    {
        var internalRequest = ToScheduleRequest(request);
        await _scheduleValidator.ValidateAndThrowAsync(internalRequest, cancellationToken);

        var response = await _notificationService.ScheduleAsync(internalRequest, cancellationToken);
        return AcceptedAtAction(nameof(GetById), new { id = response.NotificationId }, response);
    }

    [HttpPost("{id:guid}/retry")]
    [Authorize(Policy = AppPermissions.UserManagementManageEmailNotifications)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Retry(Guid id, [FromQuery] string? provider, CancellationToken cancellationToken)
    {
        await _notificationService.RetryAsync(id, provider, cancellationToken);
        return Accepted();
    }

    [HttpGet]
    [Authorize(Policy = AppPermissions.UserManagementViewNotifications)]
    [ProducesResponseType(typeof(PagedResult<NotificationResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Query([FromQuery] NotificationQueryRequest request, CancellationToken cancellationToken)
    {
        request.Channel = NotificationChannel.Email;
        var response = await _notificationService.QueryAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = AppPermissions.UserManagementViewNotifications)]
    [ProducesResponseType(typeof(NotificationDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var notification = await _notificationService.GetAsync(id, cancellationToken);
        if (notification is null)
        {
            return NotFound();
        }

        return Ok(notification);
    }

    private static SendNotificationRequest ToSendRequest(EmailSendNotificationRequest request)
    {
        return new SendNotificationRequest
        {
            Channel = NotificationChannel.Email,
            TemplateKey = request.TemplateKey,
            Subject = request.Subject,
            Body = request.Body,
            Priority = request.Priority,
            Tokens = request.Tokens,
            Recipients = request.Recipients,
            ProviderOverride = request.ProviderOverride
        };
    }

    private static ScheduleNotificationRequest ToScheduleRequest(EmailScheduleNotificationRequest request)
    {
        return new ScheduleNotificationRequest
        {
            Channel = NotificationChannel.Email,
            TemplateKey = request.TemplateKey,
            Subject = request.Subject,
            Body = request.Body,
            Priority = request.Priority,
            Tokens = request.Tokens,
            Recipients = request.Recipients,
            ProviderOverride = request.ProviderOverride,
            SendAtUtc = request.SendAtUtc
        };
    }
}
