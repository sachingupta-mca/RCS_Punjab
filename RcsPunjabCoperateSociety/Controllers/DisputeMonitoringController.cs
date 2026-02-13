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

        [HttpGet("hearings/{hearingId}")]
        public async Task<ActionResult<DisputeHearingDto>> GetHearingById(Guid hearingId, CancellationToken cancellationToken)
        {
            try
            {
                var hearing = await _monitoringService.GetHearingByIdAsync(hearingId, cancellationToken);
                if (hearing == null)
                {
                    return NotFound(new { Message = "Hearing not found" });
                }
                return Ok(hearing);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching hearing details");
                return StatusCode(500, new { Message = "An error occurred while fetching hearing details", Error = ex.Message });
            }
        }

        [HttpGet("hearings/upcoming")]
        public async Task<ActionResult<IReadOnlyCollection<DisputeCauselistItemDto>>> GetUpcomingHearings(CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                var hearings = await _monitoringService.GetUpcomingHearingsAsync(userId, cancellationToken);
                return Ok(hearings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching upcoming hearings");
                return StatusCode(500, new { Message = "An error occurred while fetching upcoming hearings", Error = ex.Message });
            }
        }

        [HttpGet("hearings")]
        public async Task<ActionResult<List<DisputeHearingDto>>> GetHearingsByCaseId([FromQuery] Guid caseId, CancellationToken cancellationToken)
        {
            try
            {
                var hearings = await _monitoringService.GetHearingsByCaseIdAsync(caseId, cancellationToken);
                return Ok(hearings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching hearings for case");
                return StatusCode(500, new { Message = "An error occurred while fetching hearings", Error = ex.Message });
            }
        }

        [HttpPost("hearings/{hearingId}/summons")]
        public async Task<ActionResult<bool>> GenerateSummons(Guid hearingId, [FromQuery] Guid caseId, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _monitoringService.GenerateSummonsAsync(caseId, hearingId, cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating summons");
                return StatusCode(500, new { Message = "An error occurred while generating summons", Error = ex.Message });
            }
        }

        // Hearing Conduct Operations
        [HttpPut("hearings/{hearingId}/attendance")]
        public async Task<ActionResult<bool>> UpdateAttendance(
            Guid hearingId,
            [FromBody] UpdateAttendanceDto dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _monitoringService.UpdateAttendanceAsync(hearingId, dto, userId, cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating attendance for hearing {HearingId}", hearingId);
                return StatusCode(500, new { Message = "An error occurred while updating attendance", Error = ex.Message });
            }
        }

        [HttpPut("hearings/{hearingId}/proceedings")]
        public async Task<ActionResult<bool>> UpdateProceedings(
            Guid hearingId,
            [FromBody] UpdateProceedingsDto dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _monitoringService.UpdateProceedingsAsync(hearingId, dto, userId, cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating proceedings for hearing {HearingId}", hearingId);
                return StatusCode(500, new { Message = "An error occurred while updating proceedings", Error = ex.Message });
            }
        }

        [HttpPut("hearings/{hearingId}/next-date")]
        public async Task<ActionResult<bool>> SetNextHearingDate(
            Guid hearingId,
            [FromBody] SetNextHearingDto dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _monitoringService.SetNextHearingDateAsync(hearingId, dto, userId, cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting next hearing date for {HearingId}", hearingId);
                return StatusCode(500, new { Message = "An error occurred while setting next hearing date", Error = ex.Message });
            }
        }

        [HttpPost("hearings/{hearingId}/ex-parte")]
        public async Task<ActionResult<bool>> ProceedExParte(
            Guid hearingId,
            CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _monitoringService.ProceedExParteAsync(hearingId, userId, cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error proceeding ex-parte for hearing {HearingId}", hearingId);
                return StatusCode(500, new { Message = "An error occurred while proceeding ex-parte", Error = ex.Message });
            }
        }

        [HttpPost("hearings/{hearingId}/final-order")]
        public async Task<ActionResult<bool>> SubmitFinalOrder(
            Guid hearingId,
            [FromForm] FinalOrderSubmissionDto dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _monitoringService.SubmitFinalOrderWithFileAsync(hearingId, dto, userId, cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting final order for hearing {HearingId}", hearingId);
                return StatusCode(500, new { Message = "An error occurred while submitting final order", Error = ex.Message });
            }
        }

        [HttpGet("case/{caseId}/details")]
        public async Task<ActionResult<DisputeCaseDetailsResponseDto>> GetCaseDetails(
            Guid caseId,
            CancellationToken cancellationToken)
        {
            try
            {
                var userId = GetCurrentUserId();
                var caseDetails = await _monitoringService.GetCaseDetailsAsync(caseId, userId, cancellationToken);
                
                if (caseDetails == null)
                {
                    return NotFound(new { Message = "Case not found" });
                }
                
                return Ok(caseDetails);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching case details for {CaseId}", caseId);
                return StatusCode(500, new { Message = "An error occurred while fetching case details", Error = ex.Message });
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
