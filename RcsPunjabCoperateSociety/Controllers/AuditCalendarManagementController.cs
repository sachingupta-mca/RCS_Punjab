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

        public AuditCalendarManagementController(IAuditCalendarService service, ILogger<AuditCalendarManagementController> logger)
        {
            _service = service;
            _logger = logger;
        }
        
        //[Authorize(Policy = AppPermissions.AuditCalendarCreate)]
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

        // [Authorize(Policy = AppPermissions.AuditCalendarUpdate)]
        // [HttpPost("rows/update")]
        // public async Task<IActionResult> UpdateDraft(AuditCalendarDto dto)
        // {
        //     if (dto.UserId == null)
        //         return Unauthorized("User ID missing.");

        //     try
        //     {
        //         await _service.UpdateDraft(dto);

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


        [HttpPost("rows/{id}/Delete")]
        public async Task<IActionResult> Delete(long id)
        {
            await _service.Delete(id);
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
    }
}
