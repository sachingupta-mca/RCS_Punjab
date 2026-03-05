using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IAuditCalendarService
    {
        Task<PagedResult<InspectorAuditCalendar>> GetList(int pageNumber, int pageSize, string? search, Guid? societyId, string? financialYear, int? scheduledMonth, string? status, DateTime? fromDate, DateTime? toDate);
        Task<PagedResult<InspectorAuditCalendar>> GetPagedList(int pageNumber, int pageSize, string? search, Guid? societyId, string? financialYear, int? scheduledMonth, string? status, DateTime? fromDate, DateTime? toDate);
        Task<IReadOnlyCollection<AuditCalendarDto>> GetApprovedListForInspector(Guid userId, CancellationToken cancellationToken);  
        Task SubmitDraft(AuditCalendarDto dto);
        Task UpdateDraft(AuditCalendarDto dto);
        // Task UpdateDraft(AuditCalendarDto dto);
        // Task StatusUpdateDraft(StatusAuditCalendarDto dto);
        // Task StatusUpdateReport(ReportAuditCalendarDto dto);
        Task Delete(Guid CalendarId);
    }
}
