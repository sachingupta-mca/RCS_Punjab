using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IAuditCalendarService
    {
        Task<PagedResult<InspectorAuditCalendar>> GetList(int pageNumber, int pageSize, string? search, long? societyId, long circleId, string? SrAuditorstatus, string? AuditOfficerStatus, DateTime? fromDate, DateTime? toDate);
        Task SubmitDraft(AuditCalendarDto dto);
        Task UpdateDraft(AuditCalendarDto dto);
        Task StatusUpdateDraft(StatusAuditCalendarDto dto);
        Task StatusUpdateReport(ReportAuditCalendarDto dto);
        Task Delete(long id);
    }
}
