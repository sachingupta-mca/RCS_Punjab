using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IAuditReportService
    {
        Task<long> SaveDraftAsync(AuditReportCreateDto dto);
        Task SubmitAsync(long reportId);
        Task ApprovedAsync(long reportId);
        Task UpdateDraftAsync(AuditReportUpdateDto dto);
        Task DeleteDraftAsync(AuditReportDeleteDto dto);
        Task<PagedResult<AuditReport>> GetList(long? reportId, string? Status, int pageNumber, int pageSize);
    }
}
