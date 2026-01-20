using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.Services.SocietyAmendment;
using RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Requests;
using System.Security.Claims;

namespace RcsPunjabCoperateSociety.Controllers.SocietyAmendment
{
    [ApiController]
    [Route("api/society-amendments")]
    [Authorize]
    public class SocietyAmendmentController : ControllerBase
    {
        private readonly ISocietyAmendmentService _service;

        public SocietyAmendmentController(ISocietyAmendmentService service)
        {
            _service = service;
        }

        /// <summary>
        /// Saves amendment draft or executes workflow action (submit, resubmit, etc.).
        /// Authentication required. Permissions are enforced at service layer based on ActionCode.
        /// </summary>
        [HttpPost("save")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Save([FromForm] SaveDraftAmendmentRequestDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized();
            }

            var amendmentId = await _service.SaveAndExecuteAsync(dto, userId);

            return Ok(new
            {
                AmendmentId = amendmentId,
                Action = dto.ActionCode ?? "SAVE"
            });
        }

        [HttpGet("{amendmentId}")]
        public async Task<IActionResult> GetById(Guid amendmentId)
        {
            var result = await _service.GetByIdAsync(amendmentId);
            if (result is null)
            {
                return NotFound();
            }
            return Ok(result);
        }

        [HttpGet("by-society/{societyId}")]
        public async Task<IActionResult> GetBySociety(Guid societyId)
        {
            var result = await _service.GetBySocietyAsync(societyId);
            return Ok(result);
        }

        [HttpGet("{amendmentId}/documents")]
        public async Task<IActionResult> GetDocuments(Guid amendmentId)
        {
            var result = await _service.GetDocumentsAsync(amendmentId);
            return Ok(result);
        }

        [HttpGet("all-submitted")]
        [Authorize(Policy = AppPermissions.AmendmentArView)]
        public async Task<IActionResult> GetAllSubmitted()
        {
            var result = await _service.GetAllSubmittedAsync();
            return Ok(result);
        }

        private Guid GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            return userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId) ? userId : Guid.Empty;
        }
    }
}
