using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface IWorkflowCasesService
{
    Task<IReadOnlyCollection<WorkflowCaseSummaryDto>> GetInboxAsync(string? status, string? role, string? module, CancellationToken cancellationToken);
    Task<PagedResult<WorkflowCaseSummaryDto>> GetInboxPagedAsync(
        string? status,
        string? role,
        string? module,
        string? search,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);
    Task<WorkflowCaseDetailDto?> GetCaseAsync(Guid caseId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<WorkflowActionConfigDto>> GetActionConfigsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<WorkflowNoteDto>> GetNotesAsync(Guid caseId, CancellationToken cancellationToken);
    Task<WorkflowNoteDto> AddNoteAsync(Guid caseId, WorkflowNoteRequestDto request, CancellationToken cancellationToken);
    Task<WorkflowActionResponseDto> PerformActionAsync(Guid caseId, WorkflowActionRequestDto request, CancellationToken cancellationToken);
    Task<(string FileName, byte[] Content, string ContentType)?> GetDocumentAsync(string documentId, CancellationToken cancellationToken);
    Task<WorkflowChecklistItemDto> UpdateChecklistItemAsync(Guid caseId, string itemId, WorkflowChecklistUpdateRequestDto request, CancellationToken cancellationToken);
    Task<WorkflowForwardFileResponseDto> ForwardFileAsync(Guid caseId, WorkflowForwardFileRequestDto request, CancellationToken cancellationToken);
    Task<WorkflowFieldReportResponseDto> UploadFieldReportAsync(Guid caseId, WorkflowFieldReportRequestDto request, CancellationToken cancellationToken);
}
