using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using System.Data;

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
        Task SaveAuditParasAsync(Guid reportId, int societyTypeId, List<AuditParaItemDto> paras, CancellationToken cancellationToken);
        Task<AuditAttachmentDto> InsertAuditDocumentAsync(int societyTypeId, Guid reportId, string attachmentType, string attachmentTitle, string? attachmentDesc, string originalFileName, string storagePath, string status, CancellationToken cancellationToken);
        Task UpdateReportStatusAsync(Guid reportId, string newStatus, IDbTransaction transaction);
        Task<IEnumerable<AuditQuestionnaireResponseDto>> GetQuestionnaireWithAnswersAsync(Guid auditId, CancellationToken cancellationToken);
        Task<AuditReportMasterDto?> GetAuditReportAsync(Guid calendarId, CancellationToken cancellationToken);
        Task<(IEnumerable<AuditQuestionnaireResponseDto> Data, int TotalCount)> GetQuestionnairePagedAsync(Guid auditId, int pageNumber, int pageSize, CancellationToken cancellationToken);
        Task<List<AuditParaItemDto>> GetAuditParasAsync(Guid reportId, CancellationToken cancellationToken);
        Task<List<AuditAttachmentDto>> GetAttachmentsAsync(Guid reportId, CancellationToken cancellationToken);
        Task<AuditAttachmentDto?> GetAttachmentByIdAsync(Guid documentId, CancellationToken cancellationToken);
        Task DeleteAllAttachmentsAsync(Guid reportId, CancellationToken cancellationToken);
    }
}
