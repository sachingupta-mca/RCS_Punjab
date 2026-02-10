using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditCalendarService : IAuditCalendarService
    {
        private readonly IAuditCalendarRepository _repo;
        private readonly IWorkflowCasesRepository _workflowCasesRepository;

        public AuditCalendarService(IAuditCalendarRepository repo, IWorkflowCasesRepository workflowCasesRepository)
        {
            _repo = repo;
            _workflowCasesRepository = workflowCasesRepository;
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

        public async Task<PagedResult<InspectorAuditCalendar>> GetPagedList(int pageNumber, int pageSize, string? search, Guid? societyId, string? financialYear, int? scheduledMonth, string? status, DateTime? fromDate, DateTime? toDate)
        {
            var result = await _repo.GetCalendarListPaged(pageNumber, pageSize, search, societyId, financialYear, scheduledMonth, status, fromDate, toDate);

            var items = result.Data.ToList();
            
            var totalCount = result.TotalCount;

            return new PagedResult<InspectorAuditCalendar>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        public Task<IReadOnlyCollection<AuditCalendarDto>> GetApprovedListForInspector(Guid userId, CancellationToken cancellationToken)
        {
            return _repo.GetApprovedListForInspector(userId, cancellationToken);
        }


        public async Task SubmitDraft(AuditCalendarDto dto)
        {

            bool isMatch = await _repo.CheckForBlockId(dto.UserId, dto.SocietyId);
            bool isSocietySelected = await _repo.CheckForSocietyId(dto.SocietyId);

            // throw new InvalidOperationException($"Value is: {isSocietySelected}");

            if(isSocietySelected)
            {
                throw new InvalidOperationException("Already selected Society cannot be selected again.");
            }

            if (!isMatch)
            {
                throw new InvalidOperationException("Society is not in the same block as the Inspector");
            }

            Guid newCalendarId = await _repo.InsertDraftAsync(dto);

            if (dto.ActionCode == "AC_SUBMIT")
            {
                string fromStatusId = "AC_DRAFT"; 
                string actionId = dto.ActionCode;
                string toStatusId = "AC_PENDING_SR_AUDITOR";                
                
                await _workflowCasesRepository.RecordWorkflowHistoryAsync(newCalendarId, fromStatusId, toStatusId, dto.UserId, "Audit Calendar Submitted", "AUDIT_CALENDAR");
            }
        }

        public async Task UpdateDraft(AuditCalendarDto dto)
        {

            bool isMatch = await _repo.CheckForBlockId(dto.UserId, dto.SocietyId);

            if (!isMatch)
            {
                throw new InvalidOperationException("Society is not in the same block as the Inspector");
            }
            
            // Fix: Fetch status BEFORE update to have correct fromStatusId
            string fromStatusId = "AC_DRAFT"; 
            try 
            {
                if (dto.CalendarId != Guid.Empty)
                {
                    var currentStatus = await _repo.GetStatusAsync(dto.CalendarId);
                    fromStatusId = currentStatus.ToString();
                }
            }
            catch 
            {
                // If not found or error, default to AC_DRAFT is acceptable for robustness
            }

            await _repo.UpdateDraftAsync(dto);

            if (dto.ActionCode == "AC_SUBMIT")
            {
                string actionId = dto.ActionCode;
                string toStatusId = "AC_PENDING_SR_AUDITOR";                
                
                await _workflowCasesRepository.RecordWorkflowHistoryAsync(dto.CalendarId, fromStatusId, toStatusId, dto.UserId, "Audit Calendar Submitted", "AUDIT_CALENDAR");
            }
        }
        

        // public async Task UpdateDraft(AuditCalendarDto dto)
        //    => await _repo.UpdateDraftAsync(dto);
        
        public async Task Delete(Guid CalendarId)
            => await _repo.DeleteAsync(CalendarId);

        // public async Task StatusUpdateDraft(StatusAuditCalendarDto dto)
        //    => await _repo.UpdateDraftStatusAsync(dto);

        // public async Task StatusUpdateReport(ReportAuditCalendarDto dto)
        //    => await _repo.UpdateReportTypeAsync(dto);

    }
}
