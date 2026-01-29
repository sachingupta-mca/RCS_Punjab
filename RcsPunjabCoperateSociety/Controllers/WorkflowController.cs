using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WorkflowController : ControllerBase
{
    private readonly IWorkflowCasesService _workflowService;
    private readonly ILogger<WorkflowController> _logger;
    private const int MaxPageSize = 100;

    public WorkflowController(IWorkflowCasesService workflowService, ILogger<WorkflowController> logger)
    {
        _workflowService = workflowService;
        _logger = logger;
    }

    [HttpGet("inbox")]
    public async Task<ActionResult<IReadOnlyCollection<WorkflowCaseSummaryDto>>> GetInboxAsync(
        [FromQuery] string? status,
        [FromQuery] string? role,
        [FromQuery] string? module,
        CancellationToken cancellationToken)
    {
        var inbox = await _workflowService.GetInboxAsync(status, role, module, cancellationToken);
        return Ok(inbox);
    }

    [HttpGet("inbox/paged")]
    public async Task<ActionResult<PagedResult<WorkflowCaseSummaryDto>>> GetInboxPagedAsync(
        [FromQuery] string? status,
        [FromQuery] string? role,
        [FromQuery] string? module,
        [FromQuery] string? search,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        pageNumber = NormalizePage(pageNumber);
        pageSize = NormalizePageSize(pageSize);
        var inbox = await _workflowService.GetInboxPagedAsync(
            status,
            role,
            module,
            search,
            pageNumber,
            pageSize,
            cancellationToken = default);
        return Ok(inbox);
    }

    [HttpGet("cases/{caseId:guid}")]
    public async Task<ActionResult<WorkflowCaseDetailDto>> GetCaseAsync(Guid caseId, CancellationToken cancellationToken)
    {
        var detail = await _workflowService.GetCaseAsync(caseId, cancellationToken);
        if (detail is null)
        {
            return NotFound();
        }

        return Ok(detail);
    }

    [HttpGet("actions")]
    public async Task<ActionResult<IReadOnlyCollection<WorkflowActionConfigDto>>> GetActionConfigsAsync(
        CancellationToken cancellationToken)
    {
        var configs = await _workflowService.GetActionConfigsAsync(cancellationToken);
        return Ok(configs);
    }

    [HttpGet("cases/{caseId:guid}/notes")]
    public async Task<ActionResult<IReadOnlyCollection<WorkflowNoteDto>>> GetCaseNotesAsync(
        Guid caseId,
        CancellationToken cancellationToken)
    {
        var notes = await _workflowService.GetNotesAsync(caseId, cancellationToken);
        return Ok(notes);
    }

    [HttpPost("cases/{caseId:guid}/notes")]
    public async Task<ActionResult<WorkflowNoteDto>> AddNoteAsync(
        Guid caseId,
        [FromBody] WorkflowNoteRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest("Note payload is required.");
        }

        var note = await _workflowService.AddNoteAsync(caseId, request, cancellationToken);
        return Ok(note);
    }

    [Authorize]
    [HttpPost("cases/{caseId:guid}/actions")]
    public async Task<ActionResult<WorkflowActionResponseDto>> PerformActionAsync(
        Guid caseId,
        [FromBody] WorkflowActionRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest("A workflow action payload is required.");
        }

        var response = await _workflowService.PerformActionAsync(caseId, request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("cases/{caseId:guid}/forward-file")]
    public async Task<ActionResult<WorkflowForwardFileResponseDto>> ForwardFileAsync(
        Guid caseId,
        [FromBody] WorkflowForwardFileRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest("Forward file payload is required.");
        }

        var response = await _workflowService.ForwardFileAsync(caseId, request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("cases/{caseId:guid}/field-report")]
    public async Task<ActionResult<WorkflowFieldReportResponseDto>> UploadFieldReportAsync(
        Guid caseId,
        [FromBody] WorkflowFieldReportRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest("Field report payload is required.");
        }

        var response = await _workflowService.UploadFieldReportAsync(caseId, request, cancellationToken);
        return Ok(response);
    }



    [HttpPatch("cases/{caseId:guid}/checklist/{itemId}")]
    public async Task<ActionResult<WorkflowChecklistItemDto>> UpdateChecklistItemAsync(
        Guid caseId,
        string itemId,
        [FromBody] WorkflowChecklistUpdateRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest("Checklist update payload is required.");
        }

        var updated = await _workflowService.UpdateChecklistItemAsync(caseId, itemId, request, cancellationToken);
        return Ok(updated);
    }

    [HttpGet("documents/{documentId}/download")]
    public async Task<IActionResult> DownloadDocumentAsync(string documentId, CancellationToken cancellationToken)
    {
        var document = await _workflowService.GetDocumentAsync(documentId, cancellationToken);
        if (!document.HasValue)
        {
            _logger.LogWarning("Document {DocumentId} was not found for workflow download.", documentId);
            return NotFound();
        }

        var (fileName, content, contentType) = document.Value;
        return File(content, contentType, fileName);
    }

    private static int NormalizePage(int pageNumber)
        => pageNumber < 1 ? 1 : pageNumber;

    private static int NormalizePageSize(int pageSize)
        => Math.Min(Math.Max(pageSize, 1), MaxPageSize);
}
