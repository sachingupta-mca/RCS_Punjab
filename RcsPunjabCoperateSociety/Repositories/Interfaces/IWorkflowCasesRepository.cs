using System.Data;
using RcsPunjabCoperateSociety.Models.Workflow;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface IWorkflowCasesRepository
{
    Task<IReadOnlyCollection<WorkflowApplicationRow>> GetRecentApplicationsAsync(int limit, CancellationToken cancellationToken);
    Task<WorkflowApplicationRow?> GetApplicationByIdAsync(Guid applicationId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<WorkflowHistoryRow>> GetWorkflowHistoryAsync(IEnumerable<Guid> applicationIds, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<WorkflowNoteRecord>> GetWorkflowNotesAsync(IEnumerable<Guid> applicationIds, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<WorkflowActionConfigRow>> GetWorkflowActionConfigsAsync(Guid userId, CancellationToken cancellationToken);
    Task<int> GetWorkflowStatusIdAsync(string statusCode, CancellationToken cancellationToken);
    Task<int> GetWorkflowActionIdAsync(string actionCode, int fromStatusId, CancellationToken cancellationToken);

    Task<WorkflowForwardedFileRecord> SaveForwardedFileAsync(WorkflowForwardedFileRecord record, CancellationToken cancellationToken);
    Task<WorkflowNoteRecord> InsertWorkflowNoteAsync(WorkflowNoteRecord note, CancellationToken cancellationToken);
    Task RecordWorkflowHistoryAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        Guid applicationId,
        string oldStatusCode,
        string newStatusCode,
        Guid fromUserId,
        string? comments,
        string moduleCode);

    Task RecordWorkflowHistoryAsync(
        Guid applicationId,
        string oldStatusCode,
        string newStatusCode,
        Guid fromUserId,
        string? comments,
        string moduleCode);
}
