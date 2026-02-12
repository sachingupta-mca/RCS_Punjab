using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuditReportsController : ControllerBase
    {
        private readonly IAuditReportService _service;
        private readonly ILogger<AuditCalendarManagementController> _logger;
        public AuditReportsController(IAuditReportService service, ILogger<AuditCalendarManagementController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpPost("Financials")]
        public async Task<ActionResult> SaveFinancialsAsync(
            [FromBody] AuditFinancialsUpdateDto request, 
            CancellationToken cancellationToken)
        {
            await _service.SaveFinancialsAsync(request, cancellationToken);
            return Ok(new { message = "Financials saved successfully" });
        }

        [HttpPost("Loans")]
        public async Task<ActionResult> SaveLoansAsync(
            [FromBody] AuditLoansUpdateDto request, 
            CancellationToken cancellationToken)
        {
            await _service.SaveLoansAsync(request, cancellationToken);
            return Ok(new { message = "Loans saved successfully" });
        }

        [HttpPost("Checklist")]
        public async Task<ActionResult> SaveChecklistAsync(
            [FromBody] AuditChecklistUpdateDto request, 
            CancellationToken cancellationToken)
        {
            await _service.SaveChecklistAsync(request, cancellationToken);
            return Ok(new { message = "Checklist saved successfully" });
        }

        [HttpPost("General")]
        public async Task<ActionResult> SaveGeneralObservationsAsync(
            [FromBody] AuditGeneralUpdateDto request, 
            CancellationToken ct)
        {
            await _service.SaveGeneralObservationsAsync(request, ct);
            return Ok(new { message = "General observations saved successfully" });
        }

        [HttpPost("Questionnaire")]
        public async Task<ActionResult> SaveQuestionnaireAsync(
            [FromBody] AuditQuestionnaireSubmitDto request, 
            CancellationToken ct)
        {
            await _service.SaveQuestionnaireAsync(request, ct);
            return Ok(new { message = "Questionnaire answers saved successfully" });
        }

        [HttpGet("Questionnaire/{auditId}")]
        public async Task<ActionResult<IEnumerable<AuditQuestionnaireResponseDto>>> GetQuestionnaire(Guid auditId, CancellationToken ct)
        {
            var result = await _service.GetQuestionnaireAsync(auditId, ct);
            return Ok(result);
        }

        [HttpGet("{auditId}")]
        public async Task<ActionResult<AuditReportMasterDto>> GetAuditReport(Guid auditId, CancellationToken ct)
        {
            var report = await _service.GetAuditReportAsync(auditId, ct);
            if (report == null) 
            {
                return Ok(new AuditReportMasterDto { AuditId = auditId, Status = "NEW" });
            }
            return Ok(report);
        }

        [HttpGet("Questionnaire/paged/{auditId}")]
        public async Task<IActionResult> GetQuestionnairePaged(Guid auditId, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        {
            try
            {
                pageNumber = pageNumber < 1 ? 1 : pageNumber;
                pageSize = Math.Min(Math.Max(pageSize, 1), 100);
                var result = await _service.GetQuestionnairePagedAsync(auditId, pageNumber, pageSize, ct);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Error fetching questionnaire page", Detail = ex.Message });
            }
        }


       
    }
}
