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
        public async Task<PagedResult<AuditCalendarDto>> GetList(int pageNumber, int pageSize, string? search)
        {
            // Map the simple 'search' string into repo filters.
            var financialYear = search ?? string.Empty;
            var circleIds = new List<long>();
            var statuses = new List<string>();
            int? month = null;

            var items = (await _repo.GetCalendarList(financialYear, circleIds, statuses, month, pageNumber, pageSize))
                        ?.ToList() ?? new List<AuditCalendarDto>();

            var totalCount = items.Count;

            return new PagedResult<AuditCalendarDto>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
               // TotalPages = pageSize > 0 ? (int)Math.Ceiling(totalCount / (double)pageSize) : 0
            };
        }

        public async Task SubmitDraft(string fy, Guid inspectorId)
            => await _repo.UpsertDraftAsync(fy, inspectorId);

        public async Task Forward(Guid id, Guid srAuditorId, string comments)
            => await _repo.ForwardAsync(id, srAuditorId, comments);

        public async Task Reject(Guid id, Guid srAuditorId, string comments)
            => await _repo.RejectAsync(id, srAuditorId, comments);

        public async Task Approve(Guid id, Guid officerId, string comments)
            => await _repo.ApproveAsync(id, officerId, comments);

        public async Task RejectByOfficer(Guid id, Guid officerId, string comments)
            => await _repo.RejectByOfficerAsync(id, officerId, comments);

        public async Task CreateChangeRequest(Guid id, Guid inspectorId, int toMonth, string reason)
            => await _repo.SubmitChangeRequest(id, inspectorId, toMonth, reason);

        public async Task DecideChangeRequest(Guid reqId, Guid officerId, bool approve, string comments)
            => await _repo.DecideChangeRequest(reqId, officerId, approve, comments);

        public async Task UpdateActualDate(Guid id, DateTime date, Guid inspectorId)
            => await _repo.UpdateActualDate(id, date, inspectorId);
    }
}