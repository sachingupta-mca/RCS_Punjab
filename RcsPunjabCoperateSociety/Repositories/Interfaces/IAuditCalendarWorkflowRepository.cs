using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IAuditCalendarWorkflowRepository
    {
        Task<IEnumerable<SrAuditorAuditCalendar>> GetSrAuditorCalendarList(Guid? societyId, long circleIds, string status, DateOnly? fromDate, DateOnly? toDate, int page, int size);
        Task<IEnumerable<AuditOfficerAuditCalendar>> GetAuditOfficerCalendarList(Guid? societyId, long circleIds, string statusbyauditofficer, DateTime? fromDate, DateTime? toDate, int page, int size);
        Task InsertCalendarChangeRequest(AuditChangeRequestDto dto);
        Task UpdateChangeRequestStatusAsync(ChangeRequestApproval dto);
        Task<IEnumerable<AuditCalendarChangeRequest>> GetAuditOfficerChangeRequestList(string status, int page, int size);
    }
}
