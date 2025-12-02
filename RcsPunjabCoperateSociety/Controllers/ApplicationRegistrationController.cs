using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Permissions;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApplicationRegistrationController : ControllerBase
{
    private readonly IApplicationRegistrationService _applicationRegistrationService;

    public ApplicationRegistrationController(IApplicationRegistrationService applicationRegistrationService)
    {
        _applicationRegistrationService = applicationRegistrationService;
    }

    [HttpPost("society-contact-details")]
    // [Authorize(Policy = ApplicationPermissions.ManageApplications)]
    public async Task<ActionResult<ApplicationRegistrationSummaryDto>> SaveSocietyContactDetailsAsync(
        [FromBody] SocietyContactDetailsRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.SaveSocietyContactDetailsAsync(request, cancellationToken);
        return CreatedAtRoute("GetApplicationRegistrationById", new { applicationId = result.ApplicationId }, result);
    }

    [HttpPut("members")]
    // [Authorize(Policy = ApplicationPermissions.ManageApplications)]
    public async Task<ActionResult<ApplicationRegistrationSummaryDto>> SaveMembersAsync(
        [FromBody] MembersUpsertRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.SaveMembersAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPut("documents-and-fees")]
    // [Authorize(Policy = ApplicationPermissions.ManageApplications)]
    public async Task<ActionResult<ApplicationRegistrationSummaryDto>> SaveDocumentsAndFeesAsync(
        [FromBody] DocumentsAndFeeRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.SaveDocumentsAndFeesAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("submit")]
    // [Authorize(Policy = ApplicationPermissions.ManageApplications)]
    public async Task<ActionResult<ApplicationRegistrationSummaryDto>> SubmitApplicationAsync(
        [FromBody] ApplicationSubmissionRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.SubmitApplicationAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{applicationId:guid}", Name = "GetApplicationRegistrationById")]
    // [Authorize(Policy = ApplicationPermissions.ViewApplications)]
    public async Task<ActionResult<ApplicationRegistrationSummaryDto>> GetByIdAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.GetByIdAsync(applicationId, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpGet("applicant/{applicantUserId:guid}")]
    // [Authorize(Policy = ApplicationPermissions.ViewApplications)]
    public async Task<ActionResult<IReadOnlyCollection<ApplicationRegistrationSummaryDto>>> GetByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken)
    {
        var result = await _applicationRegistrationService.GetByApplicantAsync(applicantUserId, cancellationToken);
        return Ok(result);
    }
}
