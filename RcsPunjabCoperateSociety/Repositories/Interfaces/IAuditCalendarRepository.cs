using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IAuditCalendarRepository
    {
        Task<IEnumerable<InspectorAuditCalendar>> GetCalendarList(long? societyId, long circleIds, string SrAuditorstatus, string AuditOfficerStatus, DateTime? fromDate, DateTime? toDate, int page, int size);
        Task InsertDraftAsync(AuditCalendarDto dto);
        Task UpdateDraftAsync(AuditCalendarDto dto);
        Task UpdateDraftStatusAsync(StatusAuditCalendarDto dto);
        Task UpdateReportTypeAsync(ReportAuditCalendarDto dto);
        Task DeleteAsync(long id);
        Task<CalendarStatus> GetStatusAsync(long calendarId);
        Task<long> GetSocietyIdByCalendarIdAsync(long calendarId);
    }

}
