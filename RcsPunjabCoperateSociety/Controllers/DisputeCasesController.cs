using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DisputeCasesController : ControllerBase
    {
        private readonly IDisputeCaseService _service;

        public DisputeCasesController(IDisputeCaseService service)
        {
            _service = service;
        }
        [HttpPost("case-details")]
        public async Task<ActionResult<DisputeCaseSummaryDto>> SaveCaseDetails([FromBody] DisputeCaseDetailsDto request, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var result = await _service.SaveCaseDetailsAsync(request, userId, cancellationToken);
            return CreatedAtRoute("GetDisputeCaseById", new { caseId = result.CaseId }, result);
        }

        [HttpPut("party-details")]
        public async Task<ActionResult<DisputeCaseSummaryDto>> SavePartyDetails([FromBody] DisputeCasePartyDetailsDto request, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            
            try 
            {
                var result = await _service.SavePartyDetailsAsync(request, userId, cancellationToken);
                return Ok(result);
            }
            catch(KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
        }

        [HttpPut("particulars")]
        public async Task<ActionResult<DisputeCaseSummaryDto>> SaveParticulars([FromBody] DisputeCaseParticularsDto request, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            
            try
            {
                var result = await _service.SaveParticularsAsync(request, userId, cancellationToken);
                return Ok(result);
            }
            catch(KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
        }

        [HttpPost("submit")]
        public async Task<ActionResult<DisputeCaseSummaryDto>> SubmitCase([FromBody] DisputeCaseSubmissionDto request, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            
            try
            {
                var result = await _service.SubmitCaseAsync(request, userId, cancellationToken);
                return Ok(new { Message = "Case submitted successfully.", Data = result });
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
            try
            {
                var userId = GetCurrentUserId();
                var paymentPayload = await _service.InitiatePaymentAsync(caseId, userId, returnUrl, cancellationToken);
                return Ok(paymentPayload);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while initiating payment", Error = ex.Message });
            }
        }
        //this is actual payment verification endpoint when payment gateway is used
        // [HttpPost("{caseId}/verify-payment")]
        // public async Task<IActionResult> VerifyPayment(Guid caseId, [FromBody] object paymentData, CancellationToken cancellationToken)
        // {
        //     var success = await _service.VerifyPaymentAsync(caseId, paymentData, cancellationToken);
        //     if (success)
        //     {
        //         return Ok(new { Message = "Payment Verified and Case Filed." });
        //     }
        //     return BadRequest(new { Message = "Payment Verification Failed." });
        // }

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

        [HttpGet("{caseId}/documents/{documentId}/download")]
        public async Task<IActionResult> DownloadDocument(Guid caseId, Guid documentId, CancellationToken cancellationToken)
        {
            var result = await _service.GetDocumentFileAsync(caseId, documentId, cancellationToken);
            if (!result.HasValue) return NotFound();

            var (fileName, content, contentType) = result.Value;
            
            // For PDFs, display them inline in the browser instead of forcing download
            if (contentType == "application/pdf")
            {
                Response.Headers.Add("Content-Disposition", $"inline; filename=\"{fileName}\"");
                return File(content, contentType);
            }
            
            return File(content, contentType, fileName);
        }

        [HttpDelete("{caseId}")]
        public async Task<IActionResult> DeleteCase(Guid caseId, CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            try
            {
                var result = await _service.DeleteCaseAsync(caseId, userId, cancellationToken);
                if (result) return Ok(new { Message = "Case deleted successfully." });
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

        [HttpGet("{caseId}", Name = "GetDisputeCaseById")]
        public async Task<ActionResult<DisputeCaseViewDto>> GetCaseById(Guid caseId, CancellationToken cancellationToken)
        {
            var result = await _service.GetCaseByIdAsync(caseId, cancellationToken);
            if (result == null) return NotFound();
            
            var userId = GetCurrentUserId();
            if (result.CreatedByUserId != userId && result.ApplicantUserId != userId) // ApplicantUserId might be null in DB/Model if not mapped, using CreatedBy
            {
                 if (result.CreatedByUserId != Guid.Empty && result.CreatedByUserId != userId)
                 {
                     return Forbid();
                 }
            }

            return Ok(result);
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
