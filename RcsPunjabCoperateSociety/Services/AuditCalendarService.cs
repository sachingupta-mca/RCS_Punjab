using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditCalendarService : IAuditCalendarService
    {
        private readonly IAuditCalendarRepository _repo;

        public AuditCalendarService(IAuditCalendarRepository repo)
        {
            _repo = repo;
        }

        // Implemented method required by IAuditCalendarService
        public async Task<PagedResult<InspectorAuditCalendar>> GetList(int pageNumber, int pageSize, string? search, Guid? societyId, long circleId, string? SrAuditorstatus, string? AuditOfficerStatus, DateTime? fromDate, DateTime? toDate)
        {
            var items = (await _repo.GetCalendarList(societyId, circleId, SrAuditorstatus, AuditOfficerStatus, fromDate, toDate, pageNumber, pageSize)) ?.ToList() ?? new List<InspectorAuditCalendar>();

            var totalCount = items.Count;

            return new PagedResult<InspectorAuditCalendar>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }


        public async Task SubmitDraft(AuditCalendarDto dto)
            => await _repo.InsertDraftAsync(dto);

        public async Task UpdateDraft(AuditCalendarDto dto)
           => await _repo.UpdateDraftAsync(dto);
        
        public async Task Delete(long id)
            => await _repo.DeleteAsync(id);

        public async Task StatusUpdateDraft(StatusAuditCalendarDto dto)
           => await _repo.UpdateDraftStatusAsync(dto);

        public async Task StatusUpdateReport(ReportAuditCalendarDto dto)
           => await _repo.UpdateReportTypeAsync(dto);

    }
}
