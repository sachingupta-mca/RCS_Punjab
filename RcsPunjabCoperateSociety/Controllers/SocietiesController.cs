using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SocietiesController : ControllerBase
{
    private readonly ISocietyMasterService _societyMasterService;

    public SocietiesController(ISocietyMasterService societyMasterService)
    {
        _societyMasterService = societyMasterService;
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<IReadOnlyCollection<SocietySummaryDto>>> GetForCurrentUserAsync(
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized();
        }

        var results = await _societyMasterService.GetSocietiesForUserAsync(userId, cancellationToken);
        return Ok(results);
    }

    [Authorize]
    [HttpGet("users/{userId:guid}")]
    public async Task<ActionResult<IReadOnlyCollection<SocietySummaryDto>>> GetForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var results = await _societyMasterService.GetSocietiesForUserAsync(userId, cancellationToken);
        return Ok(results);
    }

    [Authorize]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<SocietySummaryDto>>> GetAllAsync(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var results = await _societyMasterService.GetAllSocietiesAsync(search, cancellationToken);
        return Ok(results);
    }

    [Authorize]
    [HttpGet("audit-inspectors/{userId:guid}")]
    public async Task<ActionResult<IReadOnlyCollection<SocietySummaryDto>>> GetSocietiesForInspectorAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var results = await _societyMasterService.GetSocietiesForInspectorAsync(userId, cancellationToken);
        return Ok(results);
    }

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null && Guid.TryParse(claim.Value, out var id) ? id : Guid.Empty;
    }
}
