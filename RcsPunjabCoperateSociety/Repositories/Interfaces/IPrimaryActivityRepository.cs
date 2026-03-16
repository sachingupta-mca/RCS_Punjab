using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface IPrimaryActivityRepository
{
    Task<IReadOnlyCollection<PrimaryActivity>> GetAllAsync(CancellationToken cancellationToken);
    Task<PrimaryActivity?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<PrimaryActivity>> GetBySectorOfOperationIdAsync(int sectorOfOperationId, CancellationToken cancellationToken);
}
