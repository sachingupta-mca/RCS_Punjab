using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IDisputeHearingRepository
    {
        Task<DisputeHearing> CreateHearingAsync(DisputeHearing hearing, CancellationToken cancellationToken);
        Task<DisputeHearing?> GetHearingByIdAsync(Guid hearingId, CancellationToken cancellationToken);
        Task<IReadOnlyCollection<DisputeHearing>> GetHearingsByCaseIdAsync(Guid caseId, CancellationToken cancellationToken);
        Task<IReadOnlyCollection<DisputeHearing>> GetTodaysHearingsAsync(string courtLevel, CancellationToken cancellationToken);
        Task<DisputeHearing> UpdateHearingAsync(DisputeHearing hearing, CancellationToken cancellationToken);
    }
}
