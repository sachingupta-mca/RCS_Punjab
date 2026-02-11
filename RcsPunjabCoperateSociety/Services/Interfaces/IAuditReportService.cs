using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IAuditReportService
    {
        Task SaveFinancialsAsync(AuditFinancialsUpdateDto dto, CancellationToken cancellationToken);
        Task SaveLoansAsync(AuditLoansUpdateDto dto, CancellationToken cancellationToken);
        Task SaveChecklistAsync(AuditChecklistUpdateDto dto, CancellationToken cancellationToken);
        Task SaveGeneralObservationsAsync(AuditGeneralUpdateDto dto, CancellationToken cancellationToken);
        Task SaveQuestionnaireAsync(AuditQuestionnaireSubmitDto dto, CancellationToken cancellationToken);
        Task<IEnumerable<AuditQuestionnaireResponseDto>> GetQuestionnaireAsync(Guid auditId, CancellationToken cancellationToken);
        Task<AuditReportMasterDto?> GetAuditReportAsync(Guid auditId, CancellationToken cancellationToken);
        Task<PagedResult<AuditQuestionnaireResponseDto>> GetQuestionnairePagedAsync(Guid auditId, int pageNumber,  int pageSize, CancellationToken cancellationToken);
    }
}
