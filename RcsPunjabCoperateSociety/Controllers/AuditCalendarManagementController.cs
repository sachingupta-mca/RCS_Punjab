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

        public AuditCalendarManagementController(IAuditCalendarService service)
        {
            _service = service;
        }

        // Submit draft
        [HttpPost("rows/submit")]
        public async Task<IActionResult> SubmitDraft([FromBody] SubmitCalendarDto dto)
        {
            Guid userId = JwtHelper.GetUserId(User);
            await _service.SubmitDraft(dto.FinancialYear, userId);
            return Ok(new { message = "Draft submitted" });
        }

        // Forward by Sr Auditor
        [HttpPost("rows/{id}/forward")]
        public async Task<IActionResult> Forward(Guid id, [FromBody] ForwardDto dto)
        {
            Guid userId = JwtHelper.GetUserId(User);
            await _service.Forward(id, userId, dto.Comments);
            return Ok();
        }

        // Reject by Sr Auditor
        [HttpPost("rows/{id}/reject")]
        public async Task<IActionResult> Reject(Guid id, [FromBody] RejectDto dto)
        {
            Guid userId = JwtHelper.GetUserId(User);
            await _service.Reject(id, userId, dto.Comments);
            return Ok();
        }

        // Approve by Audit Officer
        [HttpPost("rows/{id}/approve")]
        public async Task<IActionResult> Approve(Guid id, [FromBody] ApproveDto dto)
        {
            Guid userId = JwtHelper.GetUserId(User);
            await _service.Approve(id, userId, dto.Comments);
            return Ok();
        }

        // Change Request
        [HttpPost("rows/{id}/change-requests")]
        public async Task<IActionResult> ChangeRequest(Guid id, [FromBody] ChangeRequestDto dto)
        {
            Guid userId = JwtHelper.GetUserId(User);
            await _service.CreateChangeRequest(id, userId, dto.ToMonth, dto.Reason);
            return Ok();
        }

        // Change decision
        [HttpPost("change-requests/{reqId}/decision")]
        public async Task<IActionResult> Decide(Guid reqId, [FromBody] DecisionDto dto)
        {
            Guid userId = JwtHelper.GetUserId(User);
            await _service.DecideChangeRequest(reqId, userId, dto.Approve, dto.Comments);
            return Ok();
        }

        // Update Actual Audit Date
        [HttpPost("rows/{id}/actual-date")]
        public async Task<IActionResult> UpdateActualDate(Guid id, ActualDateDto dto)
        {
            Guid userId = JwtHelper.GetUserId(User);
            await _service.UpdateActualDate(id, DateTime.Parse(dto.ActualAuditDate), userId);
            return Ok();
        }
    }


}
