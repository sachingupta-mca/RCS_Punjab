using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface ISectorOperationService
{
    Task<IReadOnlyCollection<SectorOperationDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<SectorOperationDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
}
