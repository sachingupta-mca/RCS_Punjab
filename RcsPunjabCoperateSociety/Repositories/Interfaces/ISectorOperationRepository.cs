using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface ISectorOperationRepository
{
    Task<IReadOnlyCollection<SectorOperation>> GetAllAsync(CancellationToken cancellationToken);
    Task<SectorOperation?> GetByIdAsync(int id, CancellationToken cancellationToken);
}
