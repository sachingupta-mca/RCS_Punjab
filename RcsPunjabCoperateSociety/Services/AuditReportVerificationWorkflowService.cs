using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditReportVerificationWorkflowService: IAuditReportVerificationService
    {
        private readonly IAuditReportVerificationRepository _repo;
        public AuditReportVerificationWorkflowService(IAuditReportVerificationRepository repo)
        {
            _repo = repo;
        }
        public async Task ApprovedAsync(long reportId)
        {
            await _repo.ApprovedStatusAsync(reportId, AuditConstants.COMPLETED);
        }
        public async Task<PagedResult<AuditReport>> AuditReportSrAuditorView(long? reportId, string? Status, int pageNumber, int pageSize)
        {
            var items = (await _repo.GetAuditReportSrAuditor(reportId, Status, pageNumber, pageSize))?.ToList() ?? new List<AuditReport>();

            var totalCount = items.Count;

            return new PagedResult<AuditReport>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }
        public async Task<PagedResult<AuditReport>> AuditReportAuditOfficerView(long? reportId, string? Status, int pageNumber, int pageSize)
        {
            var items = (await _repo.GetReportAuditOfficer(reportId, Status, pageNumber, pageSize))?.ToList() ?? new List<AuditReport>();

            var totalCount = items.Count;

            return new PagedResult<AuditReport>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }
        public async Task<PagedResult<AuditReport>> AuditReportChiefAuditorView(long? reportId, string? Status, int pageNumber, int pageSize)
        {
            var items = (await _repo.GetAuditReportChiefAuditor(reportId, Status, pageNumber, pageSize))?.ToList() ?? new List<AuditReport>();

            var totalCount = items.Count;

            return new PagedResult<AuditReport>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }
    }
}
