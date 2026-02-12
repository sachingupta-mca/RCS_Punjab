using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IAuditReportRepository
    {
        Task InsertFinancialsAsync(AuditFinancialsUpdateDto dto, CancellationToken cancellationToken);
        Task InsertLoansAsync(AuditLoansUpdateDto dto, CancellationToken cancellationToken);
        Task InsertChecklistAsync(AuditChecklistUpdateDto dto, CancellationToken cancellationToken);
        Task InsertGeneralObservationsAsync(AuditGeneralUpdateDto dto, CancellationToken cancellationToken);
        Task<int> GetSocietyTypeIdAsync(Guid calendarId, CancellationToken cancellationToken);
        Task<Guid> GetAuditReportIdAsync(Guid calendarId, CancellationToken cancellationToken);
        Task InsertQuestionnaireAnswersAsync(AuditQuestionnaireSubmitDto dto, int societyTypeId, Guid reportId, CancellationToken cancellationToken);
        Task<IEnumerable<AuditQuestionnaireResponseDto>> GetQuestionnaireWithAnswersAsync(Guid auditId, CancellationToken cancellationToken);
        Task<AuditReportMasterDto?> GetAuditReportAsync(Guid calendarId, CancellationToken cancellationToken);
        Task<(IEnumerable<AuditQuestionnaireResponseDto> Data, int TotalCount)> GetQuestionnairePagedAsync(Guid auditId, int pageNumber, int pageSize, CancellationToken cancellationToken);
    }
}
