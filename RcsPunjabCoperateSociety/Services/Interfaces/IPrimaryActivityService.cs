using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface IPrimaryActivityService
{
    Task<IReadOnlyCollection<PrimaryActivityDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<PrimaryActivityDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<PrimaryActivityDto>> GetBySectorOfOperationIdAsync(int sectorOfOperationId, CancellationToken cancellationToken);
}
