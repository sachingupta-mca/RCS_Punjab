using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using System.Data;


namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IAuditCalendarRepository
    {
        Task<IEnumerable<InspectorAuditCalendar>> GetCalendarList(int page, int size, string? search, Guid? societyId, string? financialYear, int? scheduledMonth, string? status, DateTime? fromDate, DateTime? toDate);
        Task<(IEnumerable<InspectorAuditCalendar> Data, int TotalCount)> GetCalendarListPaged(int page, int size, string? search, Guid? societyId, string? financialYear, int? scheduledMonth, string? status, DateTime? fromDate, DateTime? toDate);
        Task<IReadOnlyCollection<AuditCalendarDto>> GetApprovedListForInspector(Guid userId,CancellationToken cancellationToken);  
        Task<Guid> InsertDraftAsync(AuditCalendarDto dto);
        Task UpdateDraftAsync(AuditCalendarDto dto);

        // Task UpdateDraftAsync(AuditCalendarDto dto);
        // Task UpdateDraftStatusAsync(StatusAuditCalendarDto dto);
        Task UpdateDraftStatusAsync(Guid calendarId, string status, IDbTransaction transaction);
        // Task UpdateReportTypeAsync(ReportAuditCalendarDto dto);
        Task DeleteAsync(Guid id);
        Task<CalendarStatus> GetStatusAsync(Guid calendarId);
        Task<Guid> GetSocietyIdByCalendarIdAsync(Guid calendarId);
        Task<bool> CheckForBlockId(Guid userId, Guid societyId);
        Task<bool> CheckForSocietyId(Guid societyId);
    }

}
