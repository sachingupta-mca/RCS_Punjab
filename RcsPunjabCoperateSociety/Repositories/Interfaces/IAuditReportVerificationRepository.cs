using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IAuditReportVerificationRepository
    {
        Task ApprovedStatusAsync(long reportId, string status);
        Task<IEnumerable<AuditReport>> GetAuditReportSrAuditor(long? reportId, string? Active, int page, int size);
        Task<IEnumerable<AuditReport>> GetReportAuditOfficer(long? reportId, string? Active, int page, int size);
        Task<IEnumerable<AuditReport>> GetAuditReportChiefAuditor(long? reportId, string? Active, int page, int size);
    }
}
