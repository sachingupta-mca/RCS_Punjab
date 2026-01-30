using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/registrations/{applicationId:guid}/documents")]
public class RegistrationDocumentsController : ControllerBase
{
    private readonly IApplicationRegistrationService _applicationRegistrationService;

    public RegistrationDocumentsController(IApplicationRegistrationService applicationRegistrationService)
    {
        _applicationRegistrationService = applicationRegistrationService;
    }

    [HttpGet("required")]
    public async Task<ActionResult<IReadOnlyCollection<DocumentRequirementStatusDto>>> GetRequiredDocumentsAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.GetDocumentRequirementsAsync(applicationId, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<DocumentUploadDto>> UploadDocumentAsync(
        Guid applicationId,
        [FromForm] DocumentUploadFormRequestDto request,
        CancellationToken cancellationToken)
    {
        var document = await _applicationRegistrationService.UploadDocumentAsync(
            applicationId,
            request.UploadedByUserId,
            request.DocumentTypeId,
            request.File,
            request.DocumentId,
            cancellationToken);
        return Ok(document);
    }

    [HttpGet("{documentId:guid}/download")]
    public async Task<IActionResult> DownloadDocumentAsync(Guid applicationId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await _applicationRegistrationService.GetDocumentAsync(applicationId, documentId, cancellationToken);
        if (!document.HasValue)
        {
            return NotFound();
        }

        try
        {
            var (fileName, content, contentType) = document.Value;

            try 
            {
                var contentDisposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline");
                contentDisposition.SetHttpFileName(fileName);
                Response.Headers[Microsoft.Net.Http.Headers.HeaderNames.ContentDisposition] = contentDisposition.ToString();
            }
            catch (Exception ex)
            {
                 // Fallback if header generation fails
                 Response.Headers["Content-Disposition"] = "inline";
                 Console.WriteLine($"Header setting failed: {ex}");
            }

            return File(content, contentType);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message, stack = ex.StackTrace });
        }
    }

    [HttpDelete("{documentId:guid}")]
    public async Task<IActionResult> DeleteDocumentAsync(Guid applicationId, Guid documentId, CancellationToken cancellationToken)
    {
        var deleted = await _applicationRegistrationService.DeleteDocumentAsync(applicationId, documentId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
