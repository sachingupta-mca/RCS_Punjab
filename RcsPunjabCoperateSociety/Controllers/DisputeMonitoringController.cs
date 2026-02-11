using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DisputeMonitoringController : ControllerBase
    {
        private readonly IDisputeMonitoringService _monitoringService;
        private readonly ILogger<DisputeMonitoringController> _logger;

        public DisputeMonitoringController(IDisputeMonitoringService monitoringService,ILogger<DisputeMonitoringController> logger)
        {
            _monitoringService = monitoringService;
            _logger = logger;
        }
        [HttpGet("inbox")]
        public async Task<ActionResult<PaginatedResult<DisputeMonitoringInboxItemDto>>> GetInbox(
            [FromQuery] string? status,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                {
                    return Unauthorized();
                }

                var inbox = await _monitoringService.GetInboxAsync(userId, status, page, pageSize, search, cancellationToken);
                return Ok(inbox);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching inbox for dispute monitoring");
                return StatusCode(500, new { Message = "An error occurred while fetching inbox", Error = ex.Message });
            }
        }
        [HttpGet("causelist")]
        public async Task<ActionResult<IReadOnlyCollection<DisputeCauselistItemDto>>> GetCauselist([FromQuery] DateTime? date,CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                {
                    return Unauthorized();
                }
                var causelist = await _monitoringService.GetCauselistAsync(userId, date, cancellationToken);
                return Ok(causelist);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching causelist");
                return StatusCode(500, new { Message = "An error occurred while fetching causelist", Error = ex.Message });
            }
        }
        [HttpGet("statistics")]
        public async Task<ActionResult<DisputeDashboardStatisticsDto>> GetStatistics(CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                {
                    return Unauthorized();
                }
                var statistics = await _monitoringService.GetStatisticsAsync(userId, cancellationToken);
                return Ok(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching statistics");
                return StatusCode(500, new { Message = "An error occurred while fetching statistics", Error = ex.Message });
            }
        }

        [HttpGet("overwatch")]
        public async Task<ActionResult<IReadOnlyCollection<DisputeOverwatchCourtDto>>> GetOverwatch(CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                {
                    return Unauthorized();
                }
                var overwatch = await _monitoringService.GetOverwatchDashboardAsync(userId, cancellationToken);
                return Ok(overwatch);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching overwatch dashboard");
                return StatusCode(500, new { Message = "An error occurred while fetching overwatch", Error = ex.Message });
            }
        }
        [HttpPost("hearings")]
        public async Task<ActionResult<DisputeHearingDto>> CreateHearing([FromBody] CreateHearingDto request,CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                var hearing = await _monitoringService.CreateHearingAsync(request, userId, cancellationToken);
                return CreatedAtAction(nameof(GetCauselist), new { date = hearing.HearingDate.Date }, hearing);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating hearing");
                return StatusCode(500, new { Message = "An error occurred while creating hearing", Error = ex.Message });
            }
        }
        [HttpPut("hearings")]
        public async Task<ActionResult<DisputeHearingDto>> UpdateHearing([FromBody] UpdateHearingDto request,CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                var hearing = await _monitoringService.UpdateHearingAsync(request, userId, cancellationToken);
                return Ok(hearing);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating hearing");
                return StatusCode(500, new { Message = "An error occurred while updating hearing", Error = ex.Message });
            }
        }

        private Guid GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value ?? User.FindFirst("userId")?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                throw new UnauthorizedAccessException("User ID not found in token");
            }

            return userId;
        }
    }
}
