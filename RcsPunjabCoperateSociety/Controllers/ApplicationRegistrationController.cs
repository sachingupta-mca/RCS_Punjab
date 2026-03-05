using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApplicationRegistrationController : ControllerBase
{
    private readonly IApplicationRegistrationService _applicationRegistrationService;
    private const int MaxPageSize = 100;

    public ApplicationRegistrationController(IApplicationRegistrationService applicationRegistrationService)
    {
        _applicationRegistrationService = applicationRegistrationService;
    }
    [Authorize(Policy = AppPermissions.RegistrationSaveSocietyContactDetails)]
    [HttpPost("society-contact-details")]
    public async Task<ActionResult<ApplicationRegistrationSummaryDto>> SaveSocietyContactDetailsAsync([FromBody] SocietyContactDetailsRequestDto request,CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.SaveSocietyContactDetailsAsync(request, cancellationToken);
        return CreatedAtRoute("GetApplicationRegistrationById", new { applicationId = result.ApplicationId }, result);
    }
    
    [Authorize(Policy = AppPermissions.RegistrationUpdateSocietyContactDetails)]
    [HttpPut("society-contact-details/{applicationId:guid}")]
    public async Task<ActionResult<ApplicationRegistrationSummaryDto>> UpdateSocietyContactDetailsAsync(Guid applicationId,[FromBody] SocietyContactDetailsRequestDto request,CancellationToken cancellationToken)
    {
        if (request.ApplicationId.HasValue && request.ApplicationId.Value != applicationId)
        {
            return BadRequest("Application id mismatch between route and payload.");
        }

        request.ApplicationId = applicationId;
        var result = await _applicationRegistrationService.UpdateSocietyContactDetailsAsync(request, cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = AppPermissions.RegistrationSaveMembers)]
    [HttpPut("members")]
    public async Task<ActionResult<ApplicationRegistrationSummaryDto>> SaveMembersAsync([FromBody] MembersUpsertRequestDto request,CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.SaveMembersAsync(request, cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = AppPermissions.RegistrationSaveDocumentsAndFees)]
    [HttpPut("documents-and-fees")]
    public async Task<ActionResult<ApplicationRegistrationSummaryDto>> SaveDocumentsAndFeesAsync([FromBody] DocumentsAndFeeRequestDto request,CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.SaveDocumentsAndFeesAsync(request, cancellationToken);
        return Ok(result);
    }
    
    [Authorize(Policy = AppPermissions.RegistrationSubmitApplication)]
    [HttpPost("submit")]
    public async Task<ActionResult<ApplicationRegistrationSummaryDto>> SubmitApplicationAsync([FromBody] ApplicationSubmissionRequestDto request,CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.SubmitApplicationAsync(request, cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = AppPermissions.RegistrationViewById)]
    [HttpGet("{applicationId:guid}", Name = "GetApplicationRegistrationById")]
    public async Task<ActionResult<ApplicationRegistrationSummaryDto>> GetByIdAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.GetByIdAsync(applicationId, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [Authorize(Policy = AppPermissions.RegistrationViewByApplicant)]
    [HttpGet("applicant/{applicantUserId:guid}")]
    public async Task<ActionResult<IReadOnlyCollection<ApplicationRegistrationSummaryDto>>> GetByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.GetByApplicantAsync(applicantUserId, cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = AppPermissions.RegistrationViewByApplicant)]
    [HttpGet("applicant/{applicantUserId:guid}/paged")]
    public async Task<ActionResult<PagedResult<ApplicationRegistrationSummaryDto>>> GetByApplicantPagedAsync(Guid applicantUserId,[FromQuery] int pageNumber = 1,[FromQuery] int pageSize = 10,[FromQuery] string? search = null,CancellationToken cancellationToken = default)
    {
        pageNumber = NormalizePage(pageNumber);
        pageSize = NormalizePageSize(pageSize);

        var result = await _applicationRegistrationService.GetByApplicantPagedAsync(
            applicantUserId,
            search,
            pageNumber,
            pageSize,
            cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = AppPermissions.RegistrationIssueCertificate)]
    [HttpPost("{applicationId:guid}/issue-certificate")]
    public async Task<ActionResult<IssueCertificateResponseDto>> IssueCertificateAsync(Guid applicationId,[FromBody] IssueCertificateRequestDto request,CancellationToken cancellationToken)
    {
        var issuedByUserId = GetCurrentUserId();
        if (issuedByUserId == Guid.Empty)
        {
            return Unauthorized();
        }

        var result = await _applicationRegistrationService.IssueCertificateAsync(
            applicationId,
            request,
            issuedByUserId,
            cancellationToken);

        return Ok(result);
    }

    [Authorize(Policy = AppPermissions.RegistrationViewById)]
    [HttpGet("{applicationId:guid}/certificate")]
    public async Task<IActionResult> DownloadCertificateAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.GetCertificateAsync(applicationId, cancellationToken);
        if (!result.HasValue)
        {
            return NotFound("Certificate not found.");
        }

        var (fileName, content, contentType) = result.Value;
        return File(content, contentType, fileName);
    }

    [Authorize(Policy = AppPermissions.RegistrationDeleteDraft)]
    [HttpDelete("{applicationId:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid applicationId, CancellationToken cancellationToken)
    {

        var deleted = await _applicationRegistrationService.DeleteDraftAsync(applicationId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        return userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId) ? userId : Guid.Empty;
    }

    private static int NormalizePage(int pageNumber)
        => pageNumber < 1 ? 1 : pageNumber;

    private static int NormalizePageSize(int pageSize)
        => Math.Min(Math.Max(pageSize, 1), MaxPageSize);
}
