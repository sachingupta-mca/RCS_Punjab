using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Services.Interfaces;
using System.Security.Claims;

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
            CancellationToken cancellationToken)
        {
            await _service.SaveGeneralObservationsAsync(request, cancellationToken);
            return Ok(new { message = "General observations saved successfully" });
        }

        [HttpPost("Questionnaire")]
        public async Task<ActionResult> SaveQuestionnaireAsync(
            [FromBody] AuditQuestionnaireSubmitDto request, 
            CancellationToken cancellationToken)
        {
            await _service.SaveQuestionnaireAsync(request, cancellationToken);
            return Ok(new { message = "Questionnaire answers saved successfully" });
        }

        [HttpPost("AuditParas")]
        public async Task<ActionResult> SaveAuditParasAsync([FromBody] SaveAuditParasRequest request, CancellationToken cancellationToken)
        {
            await _service.SaveAuditParasAsync(request, cancellationToken);
            return Ok(new { message = "Audit Paras saved successfully" });
        }

        [HttpPost("{auditId:guid}/attachments")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult> SaveAttachments(Guid auditId, [FromForm] string metadataJson, [FromForm] List<IFormFile> files, [FromForm] string? status, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            await _service.SaveAttachmentsAsync(auditId, userId, metadataJson, files, status, cancellationToken);
            var isSubmitted = status?.ToUpper() == "SUBMITTED";
            return Ok(new { message = isSubmitted ? "Audit Report Submitted Successfully" : "Attachments Saved as Draft" });
        }

        [HttpGet("Questionnaire/{auditId}")]
        public async Task<ActionResult<IEnumerable<AuditQuestionnaireResponseDto>>> GetQuestionnaire(Guid auditId, CancellationToken cancellationToken)
        {
            var result = await _service.GetQuestionnaireAsync(auditId, cancellationToken);
            return Ok(result);
        }

        [HttpGet("{auditId}")]
        public async Task<ActionResult<AuditReportMasterDto>> GetAuditReport(Guid auditId, CancellationToken cancellationToken)
        {
            var report = await _service.GetAuditReportAsync(auditId, cancellationToken);
            if (report == null) 
            {
                return Ok(new AuditReportMasterDto { AuditId = auditId, Status = "NEW" });
            }
            return Ok(report);
        }

        [HttpGet("Questionnaire/paged/{auditId}")]
        public async Task<IActionResult> GetQuestionnairePaged(Guid auditId, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default)
        {
            try
            {
                pageNumber = pageNumber < 1 ? 1 : pageNumber;
                pageSize = Math.Min(Math.Max(pageSize, 1), 100);
                var result = await _service.GetQuestionnairePagedAsync(auditId, pageNumber, pageSize, cancellationToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Error fetching questionnaire page", Detail = ex.Message });
            }
        }

        [HttpGet("AuditParas/{auditId}")]
        public async Task<ActionResult<List<AuditParaItemDto>>> GetAuditParas(Guid auditId, CancellationToken cancellationToken)
        {
            var result = await _service.GetAuditParasAsync(auditId, cancellationToken);
            return Ok(result);
        }

        [HttpGet("{auditId:guid}/attachments")]
        public async Task<ActionResult<List<AuditAttachmentDto>>> GetAttachments(Guid auditId, CancellationToken cancellationToken)
        {
            var result = await _service.GetAttachmentsAsync(auditId, cancellationToken);
            return Ok(result);
        }

        [HttpGet("attachments/{documentId:guid}/view")]
        public async Task<IActionResult> ViewAttachment(Guid documentId, CancellationToken cancellationToken)
        {
            try 
            {
                var (fileData, contentType, fileName) = await _service.GetAttachmentFileAsync(documentId, cancellationToken);
                var contentDisposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline");
                contentDisposition.SetHttpFileName(fileName);
                Response.Headers[Microsoft.Net.Http.Headers.HeaderNames.ContentDisposition] = contentDisposition.ToString();
                return File(fileData, contentType);
            }
            catch (FileNotFoundException)
            {
                return NotFound();
            }
        }

        private Guid GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            return userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId) ? userId : Guid.Empty;
        }
       
    }
}
