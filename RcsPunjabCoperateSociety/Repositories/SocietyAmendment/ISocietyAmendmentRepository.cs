using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

// TYPE ALIAS (MANDATORY)
using SocietyAmendmentModel =
    RcsPunjabCoperateSociety.Models.SocietyAmendment.SocietyAmendment;

namespace RcsPunjabCoperateSociety.Repositories.SocietyAmendment
{
    public interface ISocietyAmendmentRepository
    {
        

        Task<Guid> InsertAmendmentAsync(SocietyAmendmentModel amendment);

        Task UpdateAmendmentAsync(
            SocietyAmendmentModel amendment,
            Guid userId);

        // Task UpdateStatusAsync(
        //     Guid amendmentId,
        //     string status,
        //     bool isLocked,
        //     Guid userId,
        //     IDbTransaction tx);

        Task<SocietyAmendmentModel?> GetByIdAsync(Guid amendmentId);

        Task<SocietyAmendmentModel?> GetLatestBySocietyAsync(Guid societyId);

        Task<IEnumerable<SocietyAmendmentModel>> GetBySocietyIdAsync(Guid societyId);

        Task<IEnumerable<SocietyAmendmentModel>> GetAllSubmittedAsync();

        Task<string?> GetStatusForUpdateAsync(Guid amendmentId, IDbTransaction tx);

    //    Task UpdateDraftStatusAsync(Guid amendmentId, string status, bool isLocked, Guid userId, IDbTransaction transaction);
        // ================= WORKFLOW =================

        // Task<int?> GetCurrentWorkflowStatusIdAsync(Guid amendmentId, IDbTransaction tx);

        Task<int?> GetCurrentWorkflowStatusIdAsync(Guid amendmentId, IDbTransaction? tx = null);

        // New method to fetch status *code* directly from history
        Task<string?> GetLatestWorkflowStatusCodeAsync(Guid amendmentId);

        Task<int> GetWorkflowStatusIdByCodeAsync(string statusCode, IDbTransaction tx);

        Task<WorkflowActionRecord> GetWorkflowActionAsync(string actionCode, int? fromStatusId, IDbTransaction tx);

        Task InsertWorkflowHistoryAsync(Guid amendmentId, int? fromStatusId, int toStatusId, int actionId, Guid userId, string? remarks, IDbTransaction tx);

        Task UpdateStatusAsync(Guid amendmentId, string status, Guid userId, DateTime? submittedAt, IDbTransaction tx);

        // Get latest remarks from workflow history
        Task<string?> GetLatestRemarksAsync(Guid amendmentId);
    }
}
