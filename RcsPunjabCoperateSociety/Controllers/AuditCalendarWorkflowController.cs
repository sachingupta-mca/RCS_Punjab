using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuditCalendarWorkflowController : ControllerBase
    {
        private readonly IAuditCalendarWorkflow _service;
        private readonly ILogger<AuditCalendarManagementController> _logger;

        public AuditCalendarWorkflowController(IAuditCalendarWorkflow service, ILogger<AuditCalendarManagementController> logger)
        {
            _service = service;
            _logger = logger;
        }
        /// <summary>
        /// This Api is used to get the List of calendar for Sr.Auditor also filter the data using Status,CircleId,SocietyId.
        /// </summary>
        /// <param name="pageNumber"></param>
        /// <param name="pageSize"></param>
        /// <param name="search"></param>
        /// <param name="societyId"></param>
        /// <param name="circleId"></param>
        /// <param name="status"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <returns></returns>
        [HttpGet("ListForSrAuditor")]
        public async Task<IActionResult> ListForSrAuditor(int pageNumber = 1, int pageSize = 10, string? search = null, long? societyId = null, long circleId = -1, string? status = null, DateOnly? fromDate = null, DateOnly? toDate = null)
        {
            try
            {
                var result = await _service.GetListForSrAuditor(pageNumber, pageSize, search, societyId, circleId, status, fromDate, toDate);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching audit_calendar list");

                // Return proper 500 response with message
                return StatusCode(500, new
                {
                    Message = "An unexpected error occurred while fetching the audit_calendar list.",
                    Detail = ex.Message
                });
            }
        }
        /// <summary>
        /// This Api is used to get the List of calendar for Audit Officer also filter the data using Status,CircleId,SocietyId.
        /// </summary>
        /// <param name="pageNumber"></param>
        /// <param name="pageSize"></param>
        /// <param name="search"></param>
        /// <param name="societyId"></param>
        /// <param name="circleId"></param>
        /// <param name="status"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <returns></returns>
        [HttpGet("ListForAuditOfficer")]
        public async Task<IActionResult> ListForAuditOfficer(int pageNumber = 1, int pageSize = 10, string? search = null, long? societyId = null, long circleId = -1, string? status = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var result = await _service.GetListForAuditOfficer(pageNumber, pageSize, search, societyId, circleId, status, fromDate, toDate);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching audit_calendar list");

                // Return proper 500 response with message
                return StatusCode(500, new
                {
                    Message = "An unexpected error occurred while fetching the audit_calendar list.",
                    Detail = ex.Message
                });
            }
        }

        /// <summary>
        /// This Api is Used for (If the Inspector wants to change the audit month, they raise a change request.)
        /// </summary>
        /// <param name="dto"></param>
        /// <returns></returns>
        [HttpPost("rows/CreateCalendarChangeRequest")]
        public async Task<IActionResult> CalendarChangeRequest(AuditChangeRequestDto dto)
        {

            if (dto.UserId == null)
                return Unauthorized("User ID missing.");
            try
            {
                await _service.CalendarChangeRequest(dto);

                return Ok(new { message = "Request submitted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "An error occurred while submitting the Request",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// This Api is used for Approved and reject the change request of audit month submitted by Inspector
        /// </summary>
        /// <param name="dto"></param>
        /// <returns></returns>
        [HttpPost("rows/ChangeRequestStatusUpdate")]
        public async Task<IActionResult> ChangeRequestStatusUpdate(ChangeRequestApproval dto)
        {
            if (dto.UserId == null)
                return Unauthorized("User ID missing.");
            try
            {
                await _service.ChangeRequestStatusUpdateDraft(dto);
                return Ok(new { message = "Request Approved successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "An error occurred while Approving the request",
                    error = ex.Message
                });
            }
        }

        [HttpGet("ChangeRequestList")]
        public async Task<IActionResult> ChangeRequestList(int pageNumber = 1, int pageSize = 10, string? status = null)
        {
            try
            {
                var result = await _service.GetChangeRequestListForAuditOfficer(pageNumber, pageSize, status);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching audit_calendar list");

                // Return proper 500 response with message
                return StatusCode(500, new
                {
                    Message = "An unexpected error occurred while fetching the audit_calendar list.",
                    Detail = ex.Message 
                });
            }
        }
    }
}
