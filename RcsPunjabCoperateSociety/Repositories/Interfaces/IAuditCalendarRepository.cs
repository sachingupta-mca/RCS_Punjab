using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IAuditCalendarRepository
    {
        Task<IEnumerable<AuditCalendarDto>> GetCalendarList(string fy, List<long> circleIds, List<string> statuses, int? month, int page, int size);

        Task UpsertDraftAsync(string fy, Guid inspectorId);

        Task ForwardAsync(Guid id, Guid srAuditorId, string comments);
        Task RejectAsync(Guid id, Guid srAuditorId, string comments);

        Task ApproveAsync(Guid id, Guid auditOfficerId, string comments);
        Task RejectByOfficerAsync(Guid id, Guid auditOfficerId, string comments);

        Task SubmitChangeRequest(Guid id, Guid inspectorId, int toMonth, string reason);
        Task DecideChangeRequest(Guid reqId, Guid officerId, bool approve, string comments);

        Task UpdateActualDate(Guid id, DateTime actualDate, Guid inspectorId);
    }

}
