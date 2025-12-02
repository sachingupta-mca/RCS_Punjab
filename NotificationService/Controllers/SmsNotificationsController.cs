using Authorization.Common.Authorization;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Domain.Enums;
using NotificationService.DTOs;
using NotificationService.Services.Interfaces;

namespace NotificationService.Controllers;

[ApiController]
[Route("api/sms-notifications")]
[Authorize]
public class SmsNotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly IValidator<SendNotificationRequest> _sendValidator;
    private readonly IValidator<ScheduleNotificationRequest> _scheduleValidator;

    public SmsNotificationsController(
        INotificationService notificationService,
        IValidator<SendNotificationRequest> sendValidator,
        IValidator<ScheduleNotificationRequest> scheduleValidator)
    {
        _notificationService = notificationService;
        _sendValidator = sendValidator;
        _scheduleValidator = scheduleValidator;
    }

    [HttpPost("send")]
    [Authorize(Policy = AppPermissions.UserManagementManageSmsNotifications)]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Send([FromBody] SmsSendNotificationRequest request, CancellationToken cancellationToken)
    {
        var internalRequest = ToSendRequest(request);
        await _sendValidator.ValidateAndThrowAsync(internalRequest, cancellationToken);

        var response = await _notificationService.SendAsync(internalRequest, cancellationToken);
        return AcceptedAtAction(nameof(GetById), new { id = response.NotificationId }, response);
    }

    [HttpPost("schedule")]
    [Authorize(Policy = AppPermissions.UserManagementManageSmsNotifications)]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Schedule([FromBody] SmsScheduleNotificationRequest request, CancellationToken cancellationToken)
    {
        var internalRequest = ToScheduleRequest(request);
        await _scheduleValidator.ValidateAndThrowAsync(internalRequest, cancellationToken);

        var response = await _notificationService.ScheduleAsync(internalRequest, cancellationToken);
        return AcceptedAtAction(nameof(GetById), new { id = response.NotificationId }, response);
    }

    [HttpPost("{id:guid}/retry")]
    [Authorize(Policy = AppPermissions.UserManagementManageSmsNotifications)]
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
        request.Channel = NotificationChannel.Sms;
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

    private static SendNotificationRequest ToSendRequest(SmsSendNotificationRequest request)
    {
        return new SendNotificationRequest
        {
            Channel = NotificationChannel.Sms,
            TemplateKey = request.TemplateKey,
            Body = request.Body,
            Priority = request.Priority,
            Tokens = request.Tokens,
            Recipients = request.Recipients,
            ProviderOverride = request.ProviderOverride
        };
    }

    private static ScheduleNotificationRequest ToScheduleRequest(SmsScheduleNotificationRequest request)
    {
        return new ScheduleNotificationRequest
        {
            Channel = NotificationChannel.Sms,
            TemplateKey = request.TemplateKey,
            Body = request.Body,
            Priority = request.Priority,
            Tokens = request.Tokens,
            Recipients = request.Recipients,
            ProviderOverride = request.ProviderOverride,
            SendAtUtc = request.SendAtUtc
        };
    }
}
