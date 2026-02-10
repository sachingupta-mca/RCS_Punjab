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

        public async Task SaveFinancialsAsync(AuditFinancialsUpdateDto dto, CancellationToken ct)
        {
            if (dto.AuditId == Guid.Empty)
            {
                throw new ArgumentException("Audit ID cannot be empty.");
            }
            await _repo.InsertFinancialsAsync(dto, ct);
        }

    }
}
