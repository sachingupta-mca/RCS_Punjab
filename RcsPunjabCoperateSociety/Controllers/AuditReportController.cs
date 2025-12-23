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
    [Route("api/audit-reports")]
    public class AuditReportsController : ControllerBase
    {
        private readonly IAuditReportService _service;
        private readonly ILogger<AuditCalendarManagementController> _logger;
        public AuditReportsController(IAuditReportService service, ILogger<AuditCalendarManagementController> logger)
        {
            _service = service;
            _logger = logger;
        }
        /// <summary>
        /// Audit report draft saving API
        /// </summary>
        [HttpPost("SaveAuditReportDraft")]
        public async Task<IActionResult> SaveDraft([FromBody] AuditReportCreateDto dto)
        {
            try
            {
                var reportId = await _service.SaveDraftAsync(dto);

                return Ok(new
                {
                    ReportId = reportId,
                    Message = "Audit report saved as draft"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving audit report draft");
                return StatusCode(500, new
                {
                    Message = "An unexpected error occurred while saving the audit report draft.",
                    Detail = ex.Message // optional, remove in production for security
                });
            }

        }

        /// <summary>
        /// Submit audit report for verification API
        /// </summary>
        [HttpPost("submitAuditReport")]
        public async Task<IActionResult> Submit(SubmitAuditReportDto dto)
        {
            try
            {
                await _service.SubmitAsync(dto.ReportId);

                return Ok(new
                {
                    Message = "Audit report submitted for verification"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting audit report");
                return StatusCode(500, new
                { 
                    Message = "An unexpected error occurred while submitting the audit report.",
                    Detail = ex.Message // optional, remove in production for security
                });
            }
            
        }

        ///// <summary>
        ///// Approve audit report API
        ///// </summary>
        //[Authorize(Policy = AppPermissions.AuditReportAuditOfficerStatusUpdate)]
        //[HttpPost("ApprovedAuditReport")]
        //public async Task<IActionResult> Approved(SubmitAuditReportDto dto)
        //{
        //    try
        //    {
        //        await _service.ApprovedAsync(dto.ReportId);

        //        return Ok(new
        //        {
        //            Message = "Audit report submitted for verification"
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error approving audit report");
        //        return StatusCode(500, new
        //        {
        //            Message = "An unexpected error occurred while approving the audit report.",
        //            Detail = ex.Message // optional, remove in production for security
        //        });
        //    }

        //}

        /// <summary>
        /// Update audit report draft API only for drafts
        /// </summary>
        [HttpPut("UpdateAuditReportDraft")]
        public async Task<IActionResult> UpdateDraft(AuditReportUpdateDto dto)
        {
            try
            {
                await _service.UpdateDraftAsync(dto);

                return Ok(new { Message = "Draft updated successfully" });
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "Error updating audit report draft");
                return StatusCode(500, new
                {
                    Message = "An unexpected error occurred while updating the audit report draft.",
                    Detail = ex.Message // optional, remove in production for security
                });
            }
        }
        /// <summary>
        /// Delete audit report draft API only for drafts
        /// </summary>
        [HttpDelete("DeleteAuditReportDraft")]
        public async Task<IActionResult> DeleteDraft(AuditReportDeleteDto dto)
        {
            try
            {
                await _service.DeleteDraftAsync(dto);

                return Ok(new { Message = "Draft deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting audit report draft");
                return StatusCode(500, new
                {
                    Message = "An unexpected error occurred while deleting the audit report draft.",
                    Detail = ex.Message // optional, remove in production for security
                });
            }
        }
        /// <summary>
        /// List of audit reports with pagination and filtering
        /// </summary>
        [HttpGet("AuditReportList")]
        public async Task<IActionResult> GetList(long? reportId, string? Status, int pageNumber = 1, int pageSize = 10)
        {
            try
            {
                var result = await _service.GetList(reportId, Status, pageNumber, pageSize);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching audit_calendar list");

                // Return proper 500 response with message
                return StatusCode(500, new
                {
                    Message = "An unexpected error occurred while fetching the audit_calendar list.",
                    Detail = ex.Message // optional, remove in production for security
                });
            }
        }
    }
}
