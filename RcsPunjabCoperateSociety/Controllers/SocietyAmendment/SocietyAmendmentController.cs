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
        private readonly RcsPunjabCoperateSociety.Repositories.Interfaces.ISocietyMasterRepository _societyMasterRepository;

        public SocietyAmendmentController(
            ISocietyAmendmentService service,
            RcsPunjabCoperateSociety.Repositories.Interfaces.ISocietyMasterRepository societyMasterRepository)
        {
            _service = service;
            _societyMasterRepository = societyMasterRepository;
        }

        /// 
        /// Saves amendment draft or executes workflow action (submit, resubmit, etc.).
        /// Authentication required. Permissions are enforced at service layer based on ActionCode.
        /// 
        [HttpPost("save")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Save([FromForm] SaveDraftAmendmentRequestDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized();
            }

            var societyIdClaim = User.FindFirst("society_id");
            Guid societyId;
            if (societyIdClaim != null && Guid.TryParse(societyIdClaim.Value, out var sid))
            {
                societyId = sid;
            }
            else
            {
                // Fallback: fetch from DB
                var societies = await _societyMasterRepository.GetSocietiesForUserAsync(userId, default);
                var society = societies.FirstOrDefault();
                if (society == null)
                {
                    return Unauthorized("User is not linked to any society.");
                }
                societyId = society.SocietyId;
            }

            var amendmentId = await _service.SaveAndExecuteAsync(dto, userId, societyId);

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
