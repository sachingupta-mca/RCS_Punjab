using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    // Controllers/AuditCalendarController.cs
    [ApiController]
    [Route("api/[controller]")]
    public class AuditCalendarManagementController : ControllerBase
    {
        private readonly IAuditCalendarService _service;
        private readonly ILogger<AuditCalendarManagementController> _logger;
        private readonly IWorkflowCasesService _workflowService;
        private const int MaxPageSize = 100;

        public AuditCalendarManagementController(IAuditCalendarService service, ILogger<AuditCalendarManagementController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet("list")]
        public async Task<IActionResult> GetList(int pageNumber = 1, int pageSize = 10, string? search = null, Guid? societyId = null, string? financialYear = null, int? scheduledMonth = null, string? status = null, DateTime? fromDate = null, DateTime? toDate = null)       
        {
            try
            {
                var result = await _service.GetList(pageNumber, pageSize, search, societyId, financialYear, scheduledMonth, status, fromDate, toDate);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching audit_calendar list");

                return StatusCode(500, new
                {
                    Message = "An unexpected error occurred while fetching the audit_calendar list.",
                    Detail = ex.Message 
                });
            }
        }

        [HttpGet("list/paged")]
        public async Task<IActionResult> GetPagedList(int pageNumber = 1, int pageSize = 10, string? search = null, Guid? societyId = null, string? financialYear = null, int? scheduledMonth = null, string? status = null, DateTime? fromDate = null, DateTime? toDate = null)       
        {
            try
            {
                pageNumber = NormalizePage(pageNumber);
                pageSize = NormalizePageSize(pageSize);
                var result = await _service.GetPagedList(pageNumber, pageSize, search, societyId, financialYear, scheduledMonth, status, fromDate, toDate);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Message = "An unexpected error occurred while fetching the audit_calendar list.",
                    Detail = ex.Message 
                });
            }
        }

        [HttpGet("audit-inspector/{userId:guid}/approved")]
        public async Task<ActionResult<IReadOnlyCollection<AuditCalendarDto>>> GetApprovedListForInspector(Guid userId, CancellationToken cancellationToken)
        {
            var results = await _service.GetApprovedListForInspector(userId, cancellationToken);
            return Ok(results);
        }
        
        [Authorize(Policy = AppPermissions.AuditCalendarCreate)]
        [HttpPost("rows/Create")]
        public async Task<IActionResult> SubmitDraft(AuditCalendarDto dto)
        {

            try
            {
                await _service.SubmitDraft(dto);

                string msg = dto.ActionCode == "AC_DRAFT" 
                ? "Draft saved successfully" 
                : "Audit Calendar submitted successfully";

                return Ok(new { message = msg });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "An error occurred while submitting the draft",
                    error = ex.Message
                });
            }
        }

        [Authorize(Policy = AppPermissions.AuditCalendarUpdate)]
        [HttpPost("rows/update/{calendarid:guid}")]
        public async Task<IActionResult> UpdateDraft(AuditCalendarDto dto)
        {
            try
            {
                await _service.UpdateDraft(dto);

                string msg = dto.ActionCode == "AC_DRAFT" 
                ? "Draft saved successfully" 
                : "Audit Calendar submitted successfully";

                return Ok(new { message = msg });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "An error occurred while submitting the draft",
                    error = ex.Message
                });
            }
        }

        [HttpDelete("rows/{CalendarId}/Delete")]
        public async Task<IActionResult> Delete(Guid CalendarId)
        {
            await _service.Delete(CalendarId);
            return Ok();
        }

        // [Authorize(Policy = AppPermissions.AuditCalendarSrAuditorStatusUpdate)]
        // [HttpPost("rows/SrAuditorStatusUpdate")]
        // public async Task<IActionResult> StatusUpdateDraft(StatusAuditCalendarDto dto)
        // {
        //     if (dto.UserId == null)
        //         return Unauthorized("User ID missing.");
        //     try
        //     {
        //         await _service.StatusUpdateDraft(dto);
        //         return Ok(new { message = "Draft updated successfully" });
        //     }
        //     catch (Exception ex)
        //     {
        //         return StatusCode(500, new
        //         {
        //             message = "An error occurred while updating the draft",
        //             error = ex.Message
        //         });
        //     }
        // }

        // [Authorize(Policy = AppPermissions.AuditCalendarAuditOfficerStatusUpdate)]
        // [HttpPost("rows/AuditOfficerStatusUpdate")]
        // public async Task<IActionResult> AuditOfficerStatusUpdateDraft(StatusAuditCalendarDto dto)
        // {
        //     if (dto.UserId == null)
        //         return Unauthorized("User ID missing.");
        //     try
        //     {
        //         await _service.StatusUpdateDraft(dto);  
        //         return Ok(new { message = "Draft updated successfully" });
        //     }
        //     catch (Exception ex)
        //     {
        //         return StatusCode(500, new
        //         {
        //             message = "An error occurred while updating the draft",
        //             error = ex.Message
        //         });
        //     }
        // }

        // [Authorize(Policy = AppPermissions.AuditCalendarAuditOfficerReportUpdate)]
        // [HttpPost("rows/AuditOfficerUpdateReport")]
        // public async Task<IActionResult> AuditOfficerUpdateReport(ReportAuditCalendarDto dto)
        // {
        //     if (dto.UserId == null)
        //         return Unauthorized("User ID missing.");
        //     try
        //     {
        //         await _service.StatusUpdateReport(dto);
        //         return Ok(new { message = "Report Type updated successfully" });
        //     }
        //     catch (Exception ex)
        //     {
        //         return StatusCode(500, new
        //         {
        //             message = "An error occurred while updating the Report",
        //             error = ex.Message
        //         });
        //     }
        // }

        // [Authorize(Policy = AppPermissions.AuditCalendarSrAuditorReportUpdate)]
        // [HttpPost("rows/SrAuditorUpdateReport")]
        // public async Task<IActionResult> SrAuditorUpdateReport(ReportAuditCalendarDto dto)
        // {
        //     if (dto.UserId == null)
        //         return Unauthorized("User ID missing.");
        //     try
        //     {
        //         await _service.StatusUpdateReport(dto);
        //         return Ok(new { message = "Report Type updated successfully" });
        //     }
        //     catch (Exception ex)
        //     {
        //         return StatusCode(500, new
        //         {
        //             message = "An error occurred while updating the Report",
        //             error = ex.Message
        //         });
        //     }
        // }

        private static int NormalizePage(int pageNumber)
        => pageNumber < 1 ? 1 : pageNumber;

        private static int NormalizePageSize(int pageSize)
        => Math.Min(Math.Max(pageSize, 1), MaxPageSize);
    }
}
