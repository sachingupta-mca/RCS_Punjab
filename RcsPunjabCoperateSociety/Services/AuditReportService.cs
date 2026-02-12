using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;
using System.Text.Json;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditReportService : IAuditReportService
    {
        private readonly IAuditReportRepository _repo;
        private readonly IAuditCalendarRepository _calendarRepo;

        public AuditReportService(IAuditReportRepository repo, IAuditCalendarRepository calendarRepo)
        {
            _repo = repo;
            _calendarRepo = calendarRepo;
        }

        public async Task SaveFinancialsAsync(AuditFinancialsUpdateDto dto, CancellationToken cancellationToken)
        {
            if (dto.AuditId == Guid.Empty)
            {
                throw new ArgumentException("Audit ID cannot be empty.");
            }
            await _repo.InsertFinancialsAsync(dto, cancellationToken);
        }

        public async Task SaveLoansAsync(AuditLoansUpdateDto dto, CancellationToken cancellationToken)
        {
            if (dto.AuditId == Guid.Empty) 
                throw new ArgumentException("Audit ID is required.");

            await _repo.InsertLoansAsync(dto, cancellationToken);
        }

        public async Task SaveChecklistAsync(AuditChecklistUpdateDto dto, CancellationToken cancellationToken)
        {
            if (dto.AuditId == Guid.Empty) throw new ArgumentException("Audit ID is required.");
            await _repo.InsertChecklistAsync(dto, cancellationToken);
        }

        public async Task SaveGeneralObservationsAsync(AuditGeneralUpdateDto dto, CancellationToken cancellationToken)
        {
            if (dto.AuditId == Guid.Empty) throw new ArgumentException("Audit ID is required.");
            await _repo.InsertGeneralObservationsAsync(dto, cancellationToken);
        }

        public async Task SaveQuestionnaireAsync(AuditQuestionnaireSubmitDto dto, CancellationToken cancellationToken)
        {
            if (dto.AuditId == Guid.Empty) 
                throw new ArgumentException("Audit ID is required.");

            if (dto.Answers == null || !dto.Answers.Any()) 
                return; 

            var societyTypeId = await _repo.GetSocietyTypeIdAsync(dto.AuditId, cancellationToken);

            var reportId = await _repo.GetAuditReportIdAsync(dto.AuditId, cancellationToken);

            await _repo.InsertQuestionnaireAnswersAsync(dto, societyTypeId, reportId, cancellationToken);
        }

        public async Task<IEnumerable<AuditQuestionnaireResponseDto>> GetQuestionnaireAsync(Guid auditId, CancellationToken ct)
        {
            if (auditId == Guid.Empty) throw new ArgumentException("Audit ID is required.");
            return await _repo.GetQuestionnaireWithAnswersAsync(auditId, ct);
        }

        public async Task<AuditReportMasterDto?> GetAuditReportAsync(Guid auditId, CancellationToken cancellationToken)
        {
            if (auditId == Guid.Empty) 
                throw new ArgumentException("Audit ID is required.");

            return await _repo.GetAuditReportAsync(auditId, cancellationToken);
        }

        public async Task<PagedResult<AuditQuestionnaireResponseDto>> GetQuestionnairePagedAsync(Guid auditId, int pageNumber, int pageSize, CancellationToken ct)
        {
            var result = await _repo.GetQuestionnairePagedAsync(auditId, pageNumber, pageSize, ct);

            return new PagedResult<AuditQuestionnaireResponseDto>
            {
                Items = result.Data.ToList(),
                TotalCount = result.TotalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

    }
}
