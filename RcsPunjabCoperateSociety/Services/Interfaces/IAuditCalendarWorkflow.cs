using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IAuditCalendarWorkflow
    {
        Task<PagedResult<SrAuditorAuditCalendar>> GetListForSrAuditor(int pageNumber, int pageSize, string? search, Guid? societyId, long circleId, string? status, DateOnly? fromDate, DateOnly? toDate);
        Task<PagedResult<AuditOfficerAuditCalendar>> GetListForAuditOfficer(int pageNumber, int pageSize, string? search, Guid? societyId, long circleId, string? status, DateTime? fromDate, DateTime? toDate);
        Task CalendarChangeRequest(AuditChangeRequestDto dto);
        Task ChangeRequestStatusUpdateDraft(ChangeRequestApproval dto);
        Task<PagedResult<AuditCalendarChangeRequest>> GetChangeRequestListForAuditOfficer(int pageNumber, int pageSize, string? status);
    }
}
