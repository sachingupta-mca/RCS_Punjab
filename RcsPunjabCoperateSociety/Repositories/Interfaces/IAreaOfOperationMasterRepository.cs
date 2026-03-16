using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface IAreaOfOperationMasterRepository
{
    Task<IReadOnlyCollection<AreaOfOperationMaster>> GetAllAsync(CancellationToken cancellationToken = default);
}
