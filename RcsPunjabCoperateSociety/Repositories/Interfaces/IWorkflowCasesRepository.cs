using RcsPunjabCoperateSociety.Models.Workflow;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface IWorkflowCasesRepository
{
    Task<IReadOnlyCollection<WorkflowApplicationRow>> GetRecentApplicationsAsync(int limit, CancellationToken cancellationToken);
    Task<int> GetWorkflowStatusIdAsync(string statusCode, CancellationToken cancellationToken);
    Task<int> GetWorkflowActionIdAsync(string actionCode, int fromStatusId, CancellationToken cancellationToken);
    Task PersistWorkflowTransitionAsync(
        Guid applicationId,
        WorkflowTransitionPlan plan,
        int fromStatusId,
        int toStatusId,
        int actionId,
        Guid actorUserId,
        CancellationToken cancellationToken);
}
