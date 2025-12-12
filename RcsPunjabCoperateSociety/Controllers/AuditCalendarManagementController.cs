using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;

namespace RcsPunjabCoperateSociety.Controllers
{
    // Controllers/AuditCalendarController.cs
    [ApiController]
    [Route("api/audit-calendar")]
    public class AuditCalendarManagementController : ControllerBase
    {
        private readonly IAuditCalendarService _service;
        private readonly ILogger<AuditCalendarManagementController> _logger;

        public AuditCalendarManagementController(IAuditCalendarService service, ILogger<AuditCalendarManagementController> logger)
        {
            _service = service;
            _logger = logger;
        }
        /// <summary>
        /// This Api is used for submit the draft audit calendar 
        /// </summary>
        /// <param name="dto"></param>
        /// <returns></returns>
        [HttpPost("rows/Create")]
        public async Task<IActionResult> SubmitDraft(AuditCalendarDto dto)
        {
            
            if (dto.UserId == null)
                return Unauthorized("User ID missing.");

            try
            {
                await _service.SubmitDraft(dto);

                return Ok(new { message = "Draft submitted successfully" });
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

        /// <summary>
        /// This Api is used for Update the draft audit calendar 
        /// </summary>
        /// <param name="dto"></param>
        /// <returns></returns>
        [HttpPost("rows/update")]
        public async Task<IActionResult> UpdateDraft(AuditCalendarDto dto)
        {
            if (dto.UserId == null)
                return Unauthorized("User ID missing.");

            try
            {
                await _service.UpdateDraft(dto);

                return Ok(new { message = "Draft updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "An error occurred while updating the draft",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// This Api is used to get the List of calendar for Inspector, Also filter the data using Status,CircleId,SocietyId.
        /// </summary>
        /// <param name="pageNumber"></param>
        /// <param name="pageSize"></param>
        /// <param name="search"></param>
        /// <param name="societyId"></param>
        /// <param name="circleId"></param>
        /// <param name="SrAuditorstatus"></param>
        /// <param name="AuditOfficerStatus"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <returns></returns>
        [HttpGet("list")]
        public async Task<IActionResult> GetList(int pageNumber = 1, int pageSize = 10, string? search = null, long? societyId = null, long circleId = -1, string? SrAuditorstatus = null, string? AuditOfficerStatus = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var result = await _service.GetList(pageNumber, pageSize, search, societyId, circleId, SrAuditorstatus, AuditOfficerStatus, fromDate, toDate);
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

        /// <summary>
        /// This Api is used for deleting the submitted calendar by Inspector.
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
       [HttpPost("rows/{id}/Delete")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _service.Delete(id);
            return Ok();
        }

        /// <summary>
        /// This Api is used for Approve and Reject the submitted calendar by Inspector.
        /// </summary>
        /// <param name="dto"></param>
        /// <returns></returns>
        [HttpPost("rows/StatusUpdate")]
        public async Task<IActionResult> StatusUpdateDraft(StatusAuditCalendarDto dto)
        {
            if (dto.UserId == null)
                return Unauthorized("User ID missing.");
            try
            {
                await _service.StatusUpdateDraft(dto);
                return Ok(new { message = "Draft updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "An error occurred while updating the draft",
                    error = ex.Message
                });
            }
        }
    }
}
