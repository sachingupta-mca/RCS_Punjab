using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.Services.AnnualReturn;
using RcsPunjabCoperateSociety.DTOs.AnnualReturn;
using System.Security.Claims;

namespace RcsPunjabCoperateSociety.Controllers.AnnualReturn
{
    [ApiController]
    [Route("api/annual-return")]
    // [Authorize]
    public class AnnualReturnController : ControllerBase
    {
        private readonly IAnnualReturnService _service;
        private readonly RcsPunjabCoperateSociety.Repositories.Interfaces.ISocietyMasterRepository _societyMasterRepository;

        public AnnualReturnController(
            IAnnualReturnService service,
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
        public async Task<IActionResult> Save([FromForm] SaveAnnualReturnRequestDto dto)
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized();
            }

            dto.UserId = userId;

            var annualReturnId = await _service.SaveAndExecuteAsync(dto, userId);

            return Ok(new
            {
                AnnualReturnId = annualReturnId,
                Action = dto.ActionCode ?? "SAVE"
            });
        }

        [HttpGet("{annualReturnId}")]
        public async Task<IActionResult> GetById(Guid annualReturnId)
        {
            var result = await _service.GetByIdAsync(annualReturnId);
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

        [HttpGet("my-annualreturns")]
        public async Task<IActionResult> GetMyAnnualReturns()
        {
            var userId = GetCurrentUserId();
            
            if (userId == Guid.Empty)
            {
                return Unauthorized();
            }

            // dto.UserId = userId;

            if (userId == Guid.Empty) return Unauthorized();

            // Resolve society ID (same logic as Save)
            var societyIdClaim = User.FindFirst("society_id");
            Guid societyId;
            if (societyIdClaim != null && Guid.TryParse(societyIdClaim.Value, out var sid))
            {
                societyId = sid;
            }
            else
            {
                var societies = await _societyMasterRepository.GetSocietiesForUserAsync(userId, default);
                var society = societies.FirstOrDefault();
                if (society == null) return Ok(new List<object>()); // No society linked, return empty list
                societyId = society.SocietyId;
            }

            var result = await _service.GetBySocietyAsync(societyId);
            return Ok(result);
        }

        [HttpGet("{annualReturnId}/documents")]
        public async Task<IActionResult> GetDocuments(Guid annualReturnId)
        {
            var result = await _service.GetDocumentsAsync(annualReturnId);
            return Ok(result);
        }

        [HttpGet("all-submitted")]
        // [Authorize(Policy = AppPermissions.AmendmentArView)]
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
