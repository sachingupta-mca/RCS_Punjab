using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IAuditReportRepository
    {
        Task<long> CreateAsync(AuditReport report);
        Task InsertParasAsync(long reportId, List<AuditPara> paras);
        Task UpdateStatusAsync(long reportId, string status);
        Task ApprovedStatusAsync(long reportId, string status);
        Task<AuditReport?> GetByIdAsync(long reportId);
        Task UpdateAsync(AuditReport report);
        Task DeleteAsync(long reportId, bool Status);
        Task DeleteParasByReportIdAsync(long reportId, bool Status);
        Task<IEnumerable<AuditReport>> GetAuditReportList(long? reportId, string? Active, int page, int size);
        Task<AuditPara?> GetParaByIdAsync(long paraId);
        Task UpdateParaAsync(AuditPara para);
        Task UpdateParaStatusAsync(long paraId, string status, Guid? userId = null);
    }
}
