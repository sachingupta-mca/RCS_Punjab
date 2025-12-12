using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IAuditCalendarService
    {
        Task<PagedResult<AuditCalendarDto>> GetList(int pageNumber, int pageSize, string? search);
        Task SubmitDraft(string fy, Guid inspectorId);
        Task Forward(Guid id, Guid srAuditorId, string comments);
        Task Reject(Guid id, Guid srAuditorId, string comments);
        Task Approve(Guid id, Guid officerId, string comments);
        Task RejectByOfficer(Guid id, Guid officerId, string comments);
        Task CreateChangeRequest(Guid id, Guid inspectorId, int toMonth, string reason);
        Task DecideChangeRequest(Guid reqId, Guid officerId, bool approve, string comments);
        Task UpdateActualDate(Guid id, DateTime date, Guid inspectorId);
    }

}
