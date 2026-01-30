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

            var annualReturnId = await _service.SaveAndExecuteAsync(dto, userId, societyId);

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

        // [HttpGet("documents/{annualReturnId}/{documentType}/view")]
        // public async Task<IActionResult> GetDocumentContent(Guid annualReturnId, string documentType)
        // {
        //     var docs = await _service.GetDocumentsAsync(annualReturnId);
        //     var doc = docs.FirstOrDefault(d => d.DocumentType.Equals(documentType, StringComparison.OrdinalIgnoreCase));

        //     if (doc == null) return NotFound("Document not found.");

        //     // Construct physical path - Assuming Service stores relative path or we can reconstruct it.
        //     // In Service: var filePath = Path.Combine(uploadDirectory, storedFileName);
        //     // We need the full path. The DTO currently doesn't expose the full path, only properties.
        //     // I should probably add a method in Service to get the Physical Path or Stream.
        //     // But for now, let's assume valid access.
            
        //     // To properly serve, I need the file path. 
        //     // The `GetDocumentsAsync` returns `AmendmentDocumentResponseDto` which might not have the path.
        //     // I'll check the service implementation again.
        //     // Wait, I can't access the file path from here if it's not in the DTO.
        //     // I will add a new method in Service `GetDocumentFileAsync`.
            
        //     var fileBytes = await _service.GetDocumentBytesAsync(annualReturnId, documentType);
        //     if (fileBytes.Bytes == null) return NotFound();

        //     return File(fileBytes.Bytes, fileBytes.ContentType, fileBytes.FileName);
        // }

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
