using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;
using NotificationService.DTOs;
using NotificationService.Services.Interfaces;

namespace NotificationService.Controllers;

[ApiController]
[Route("api/templates")]
[Authorize]
public class TemplatesController : ControllerBase
{
    private readonly ITemplateService _templateService;

    public TemplatesController(ITemplateService templateService)
    {
        _templateService = templateService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<TemplateDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTemplates([FromQuery] string? channel, CancellationToken cancellationToken)
    {
        NotificationChannel? parsedChannel = ParseChannel(channel);
        var templates = await _templateService.GetTemplatesAsync(parsedChannel, cancellationToken);
        return Ok(templates.Select(Map));
    }

    [HttpGet("{channel}/{key}")]
    [ProducesResponseType(typeof(TemplateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTemplate(string channel, string key, CancellationToken cancellationToken)
    {
        var parsedChannel = ParseChannel(channel);
        if (!parsedChannel.HasValue)
        {
            return NotFound();
        }

        var template = await _templateService.GetTemplateAsync(key, parsedChannel.Value, cancellationToken);
        if (template is null)
        {
            return NotFound();
        }

        return Ok(Map(template));
    }

    private static TemplateDto Map(Template template)
    {
        return new TemplateDto
        {
            Id = template.Id,
            Key = template.Key,
            Channel = template.Channel,
            Subject = template.Subject,
            Body = template.Body,
            Locale = template.Locale
        };
    }

    private static NotificationChannel? ParseChannel(string? channel)
    {
        if (string.IsNullOrWhiteSpace(channel))
        {
            return null;
        }

        return Enum.TryParse<NotificationChannel>(channel, true, out var parsed)
            ? parsed
            : null;
    }
}
