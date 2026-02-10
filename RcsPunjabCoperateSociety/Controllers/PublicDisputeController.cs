using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [AllowAnonymous]
    public class PublicDisputeController : ControllerBase
    {
        private readonly IDisputeMonitoringService _monitoringService;
        private readonly ILogger<PublicDisputeController> _logger;

        public PublicDisputeController(
            IDisputeMonitoringService monitoringService,
            ILogger<PublicDisputeController> logger)
        {
            _monitoringService = monitoringService;
            _logger = logger;
        }

        /// <summary>
        /// Track case status by case number (public endpoint, no authentication required)
        /// </summary>
        /// <param name="caseNumber">Case number (e.g., AR-LUD/DIS/2026/0001)</param>
        [HttpGet("track/{caseNumber}")]
        public async Task<ActionResult<PublicCaseTrackingDto>> TrackCase(
            string caseNumber,
            CancellationToken cancellationToken)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(caseNumber))
                {
                    return BadRequest(new { Message = "Case number is required" });
                }

                var caseDetails = await _monitoringService.TrackCasePublicAsync(caseNumber, cancellationToken);
                
                if (caseDetails == null)
                {
                    return NotFound(new { Message = $"Case {caseNumber} not found" });
                }

                return Ok(caseDetails);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error tracking case {CaseNumber}", caseNumber);
                return StatusCode(500, new { Message = "An error occurred while tracking the case", Error = ex.Message });
            }
        }
    }
}
