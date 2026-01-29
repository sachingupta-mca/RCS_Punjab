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

        public async Task<PagedResult<InspectorAuditCalendar>> GetList(int pageNumber, int pageSize, string? search, Guid? societyId, string? financialYear,  int? scheduledMonth, string? status, DateTime? fromDate, DateTime? toDate)
        {
            var items = (await _repo.GetCalendarList(pageNumber, pageSize, search, societyId, financialYear, scheduledMonth, status, fromDate, toDate))?.ToList() ?? new List<InspectorAuditCalendar>();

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
        {

            bool isMatch = await _repo.CheckForBlockId(dto.UserId, dto.SocietyId);

            if (!isMatch)
            {
                throw new InvalidOperationException("Society is not in the same block as the Inspector");
            }

            string status = dto.ActionCode == "AC_DRAFT" 
                ? "DRAFT" 
                : "SUBMITTED";

            Guid newCalendarId = await _repo.InsertDraftAsync(dto, status);

            if (dto.ActionCode == "AC_SUBMIT")
            {
                string? fromStatusId = null;
                string actionId = dto.ActionCode;
                string toStatusId = "AC_PENDING_SR_AUDITOR";                
                
                await _repo.InsertWorkflowAsync(newCalendarId, dto.UserId, fromStatusId, toStatusId, actionId);
            }
        }
        

        // public async Task UpdateDraft(AuditCalendarDto dto)
        //    => await _repo.UpdateDraftAsync(dto);
        
        public async Task Delete(long id)
            => await _repo.DeleteAsync(id);

        // public async Task StatusUpdateDraft(StatusAuditCalendarDto dto)
        //    => await _repo.UpdateDraftStatusAsync(dto);

        // public async Task StatusUpdateReport(ReportAuditCalendarDto dto)
        //    => await _repo.UpdateReportTypeAsync(dto);

    }
}
