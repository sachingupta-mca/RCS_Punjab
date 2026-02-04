using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // Require Auth for all endpoints
    public class DisputeCasesController : ControllerBase
    {
        private readonly IDisputeCaseService _service;

        public DisputeCasesController(IDisputeCaseService service)
        {
            _service = service;
        }

        [HttpPost("case-details")]
        public async Task<IActionResult> SaveCaseDetails([FromBody] DisputeCaseDetailsDto request, CancellationToken cancellationToken)
        {
            request.CreatedByUserId = GetCurrentUserId();
            // If updating, check if user is allowed (handled in service or here via UserId check)
            
            var result = await _service.SaveCaseDetailsAsync(request, cancellationToken);
            return Ok(result);
        }

        [HttpPut("party-details")]
        public async Task<IActionResult> SavePartyDetails([FromBody] DisputeCasePartyDetailsDto request, CancellationToken cancellationToken)
        {
            request.UpdatedByUserId = GetCurrentUserId();
            try 
            {
                var result = await _service.SavePartyDetailsAsync(request, cancellationToken);
                return Ok(result);
            }
            catch(KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
        }

        [HttpPut("particulars")]
        public async Task<IActionResult> SaveParticulars([FromBody] DisputeCaseParticularsDto request, CancellationToken cancellationToken)
        {
            request.UpdatedByUserId = GetCurrentUserId();
            try
            {
                var result = await _service.SaveParticularsAsync(request, cancellationToken);
                return Ok(result);
            }
            catch(KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
        }

        [HttpPost("submit")]
        public async Task<IActionResult> SubmitCase([FromBody] DisputeCaseSubmissionDto request, CancellationToken cancellationToken)
        {
            request.SubmittedByUserId = GetCurrentUserId();
             try
            {
                var result = await _service.SubmitCaseAsync(request, cancellationToken);
                return Ok(result);
            }
            catch(KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch(InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }



        [HttpGet("my-disputes")]
        public async Task<IActionResult> GetMyDisputes(CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var result = await _service.GetMyDisputesAsync(userId, cancellationToken);
            return Ok(result);
        }

        [HttpPost("{caseId}/initiate-payment")]
        public async Task<IActionResult> InitiatePayment(Guid caseId, [FromQuery] string returnUrl, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var paymentPayload = await _service.InitiatePaymentAsync(caseId, userId, returnUrl, cancellationToken);
            return Ok(paymentPayload);
        }

        [HttpPost("{caseId}/verify-payment")]
        public async Task<IActionResult> VerifyPayment(Guid caseId, [FromBody] object paymentData, CancellationToken cancellationToken)
        {
            var success = await _service.VerifyPaymentAsync(caseId, paymentData, cancellationToken);
            if (success)
            {
                return Ok(new { Message = "Payment Verified and Case Filed." });
            }
            return BadRequest(new { Message = "Payment Verification Failed." });
        }

        [HttpPost("{caseId}/documents")]
        public async Task<IActionResult> UploadDocument(Guid caseId, [FromForm] DisputeDocumentUploadDto request, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var doc = await _service.UploadDocumentAsync(caseId, request.File, request.DocumentTypeId, userId, cancellationToken);
            return Ok(doc);
        }

        [HttpGet("{caseId}/documents")]
        public async Task<IActionResult> GetDocuments(Guid caseId, CancellationToken cancellationToken)
        {
            var result = await _service.GetDocumentsAsync(caseId, cancellationToken);
            return Ok(result);
        }

        [HttpDelete("{caseId}")]
        public async Task<IActionResult> DeleteCase(Guid caseId, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            try
            {
                var result = await _service.DeleteCaseAsync(caseId, userId, cancellationToken);
                if (result) return NoContent();
                return BadRequest("Failed to delete case.");
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

        private Guid GetCurrentUserId()
        {
            var claim = User.FindFirst("sub") ?? User.FindFirst("userId") ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (claim != null && Guid.TryParse(claim.Value, out var id))
            {
                return id;
            }
            throw new UnauthorizedAccessException("User ID not found in token.");
        }
    }
}
