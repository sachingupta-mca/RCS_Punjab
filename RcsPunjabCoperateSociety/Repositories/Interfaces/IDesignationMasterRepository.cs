using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface IDesignationMasterRepository
{
    Task<IReadOnlyCollection<DesignationMaster>> GetAllAsync(CancellationToken cancellationToken = default);
}
