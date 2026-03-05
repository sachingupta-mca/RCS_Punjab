using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuditVerificationWorkflowController : ControllerBase
    {
        private readonly IAuditReportVerificationService _service;
        private readonly ILogger<AuditVerificationWorkflowController> _logger;
        public AuditVerificationWorkflowController(IAuditReportVerificationService service, ILogger<AuditVerificationWorkflowController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>
        /// Approve audit report API
        /// </summary>
        // [Authorize(Policy = AppPermissions.AuditReportSrAuditorStatusUpdate)]
        // [HttpPost("ApprovedAuditReportBySrAuditor")]
        // public async Task<IActionResult> ApprovedBySrAuditor(SubmitAuditReportDto dto)
        // {
        //     try
        //     {
        //         await _service.ApprovedAsync(dto.ReportId);

        //         return Ok(new
        //         {
        //             Message = "Audit report submitted for verification"
        //         });
        //     }
        //     catch (Exception ex)
        //     {
        //         _logger.LogError(ex, "Error approving audit report");
        //         return StatusCode(500, new
        //         {                                                  
        //             Message = "An unexpected error occurred while approving the audit report.",
        //             Detail = ex.Message // optional, remove in production for security
        //         });
        //     }
        // }

        /// <summary>
        /// Approve audit report API
        /// </summary>
        // [Authorize(Policy = AppPermissions.AuditReportAuditOfficerStatusUpdate)]
        // [HttpPost("ApprovedAuditReportByAuditOfficer")]
        // public async Task<IActionResult> ApprovedByAuditOfficer(SubmitAuditReportDto dto)
        // {
        //     try
        //     {
        //         await _service.ApprovedAsync(dto.ReportId);

        //         return Ok(new
        //         {
        //             Message = "Audit report submitted for verification"
        //         });
        //     }
        //     catch (Exception ex)
        //     {
        //         _logger.LogError(ex, "Error approving audit report");
        //         return StatusCode(500, new
        //         {
        //             Message = "An unexpected error occurred while approving the audit report.",
        //             Detail = ex.Message // optional, remove in production for security
        //         });
        //     }
        // }

        /// <summary>
        /// Approve audit report API
        /// </summary>
        // [Authorize(Policy = AppPermissions.AuditReportChiefAuditorStatusUpdate)]
        // [HttpPost("ApprovedAuditReportByChiefAuditor")]
        // public async Task<IActionResult> ApprovedByChiefAuditor(SubmitAuditReportDto dto)
        // {
        //     try
        //     {
        //         await _service.ApprovedAsync(dto.ReportId);

        //         return Ok(new
        //         {
        //             Message = "Audit report submitted for verification"
        //         });
        //     }
        //     catch (Exception ex)
        //     {
        //         _logger.LogError(ex, "Error approving audit report");
        //         return StatusCode(500, new
        //         {
        //             Message = "An unexpected error occurred while approving the audit report.",
        //             Detail = ex.Message // optional, remove in production for security
        //         });
        //     }
        // }

        /// <summary>
        /// List of audit reports with pagination and filtering
        /// </summary>
        // [Authorize(Policy = AppPermissions.AuditReportSrAuditorView)]
        // [HttpGet("AuditReportSrAuditorView")]
        // public async Task<IActionResult> AuditReportSrAuditorView(long? reportId, string? Status, int pageNumber = 1, int pageSize = 10)
        // {
        //     try
        //     {
        //         var result = await _service.AuditReportSrAuditorView(reportId, Status, pageNumber, pageSize);
        //         return Ok(result);
        //     }
        //     catch (Exception ex)
        //     {  
        //         _logger.LogError(ex, "Error fetching audit_calendar list");

        //         // Return proper 500 response with message
        //         return StatusCode(500, new
        //         {
        //             Message = "An unexpected error occurred while fetching the audit_calendar list.",
        //             Detail = ex.Message // optional, remove in production for security
        //         });
        //     }
        // }

        /// <summary>
        /// List of audit reports with pagination and filtering
        /// </summary>
        // [Authorize(Policy = AppPermissions.AuditReportAuditOfficerView)]
        // [HttpGet("AuditReportAuditOfficerView")]
        // public async Task<IActionResult> AuditReportAuditOfficerView(long? reportId, string? Status, int pageNumber = 1, int pageSize = 10)
        // {
        //     try
        //     {
        //         var result = await _service.AuditReportAuditOfficerView(reportId, Status, pageNumber, pageSize);
        //         return Ok(result);
        //     }
        //     catch (Exception ex)
        //     {
        //         _logger.LogError(ex, "Error fetching audit_calendar list");

        //         // Return proper 500 response with message
        //         return StatusCode(500, new
        //         {
        //             Message = "An unexpected error occurred while fetching the audit_calendar list.",
        //             Detail = ex.Message // optional, remove in production for security
        //         });
        //     }
        // }

        /// <summary>
        /// List of audit reports with pagination and filtering
        /// </summary>
        // [Authorize(Policy = AppPermissions.AuditReportChiefAuditorView)]
        // [HttpGet("AuditReportChiefAuditorView")]
        // public async Task<IActionResult> AuditReportChiefAuditorView(long? reportId, string? Status, int pageNumber = 1, int pageSize = 10)
        // {
        //     try
        //     {
        //         var result = await _service.AuditReportChiefAuditorView(reportId, Status, pageNumber, pageSize);
        //         return Ok(result);
        //     }
        //     catch (Exception ex)
        //     {
        //         _logger.LogError(ex, "Error fetching audit_calendar list");

        //         // Return proper 500 response with message
        //         return StatusCode(500, new
        //         {
        //             Message = "An unexpected error occurred while fetching the audit_calendar list.",
        //             Detail = ex.Message // optional, remove in production for security
        //         });
        //     }
        // }

    }
}
