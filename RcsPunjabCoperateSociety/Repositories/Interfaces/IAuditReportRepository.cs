using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IAuditReportRepository
    {
        Task InsertFinancialsAsync(AuditFinancialsUpdateDto dto, CancellationToken ct);
    }
}
