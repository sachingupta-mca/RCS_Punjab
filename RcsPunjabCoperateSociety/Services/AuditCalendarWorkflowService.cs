using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditCalendarWorkflowService : IAuditCalendarWorkflow
    {
        private readonly IAuditCalendarWorkflowRepository _repo;
        public AuditCalendarWorkflowService(IAuditCalendarWorkflowRepository repo)
        {
            _repo = repo;
        }

        public async Task<PagedResult<SrAuditorAuditCalendar>> GetListForSrAuditor(int pageNumber, int pageSize, string? search, long? societyId, long circleId, string? status, DateOnly? fromDate, DateOnly? toDate)
        {
            try
            {
                var items = (await _repo.GetSrAuditorCalendarList(societyId, circleId, status, fromDate, toDate, pageNumber, pageSize))?.ToList() ?? new List<SrAuditorAuditCalendar>();

                var totalCount = items.Count;

                return new PagedResult<SrAuditorAuditCalendar>
                {
                    Items = items,
                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                // Log the exception
                //_logger.LogError(ex, "Error in GetListForSrAuditor");

                // Return empty but valid response
                return new PagedResult<SrAuditorAuditCalendar>
                {
                    Items = new List<SrAuditorAuditCalendar>(),
                    TotalCount = 0,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }

        }
        public async Task<PagedResult<AuditOfficerAuditCalendar>> GetListForAuditOfficer(int pageNumber, int pageSize, string? search, long? societyId, long circleId, string? status, DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                var items = (await _repo.GetAuditOfficerCalendarList(societyId, circleId, status, fromDate, toDate, pageNumber, pageSize))?.ToList() ?? new List<AuditOfficerAuditCalendar>();

                var totalCount = items.Count;

                return new PagedResult<AuditOfficerAuditCalendar>
                {
                    Items = items,
                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                return new PagedResult<AuditOfficerAuditCalendar>
                {
                    Items = new List<AuditOfficerAuditCalendar>(),
                    TotalCount = 0,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }
           
        }
        public async Task CalendarChangeRequest(AuditChangeRequestDto dto)
            => await _repo.InsertCalendarChangeRequest(dto);

        public async Task ChangeRequestStatusUpdateDraft(ChangeRequestApproval dto)
           => await _repo.UpdateChangeRequestStatusAsync(dto);

        public async Task<PagedResult<AuditCalendarChangeRequest>> GetChangeRequestListForAuditOfficer(int pageNumber, int pageSize, string? status)
        {
            try
            {
                var items = (await _repo.GetAuditOfficerChangeRequestList( status, pageNumber, pageSize))?.ToList() ?? new List<AuditCalendarChangeRequest>();

                var totalCount = items.Count;

                return new PagedResult<AuditCalendarChangeRequest>
                {
                    Items = items,
                    TotalCount = totalCount,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                // Log the exception
                //_logger.LogError(ex, "Error in GetListForSrAuditor");

                // Return empty but valid response
                return new PagedResult<AuditCalendarChangeRequest>
                {
                    Items = new List<AuditCalendarChangeRequest>(),
                    TotalCount = 0,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }

        }
    }
}
