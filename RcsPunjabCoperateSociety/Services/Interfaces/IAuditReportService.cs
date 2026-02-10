using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IAuditReportService
    {
        Task SaveFinancialsAsync(AuditFinancialsUpdateDto dto, CancellationToken ct);
    }
}
