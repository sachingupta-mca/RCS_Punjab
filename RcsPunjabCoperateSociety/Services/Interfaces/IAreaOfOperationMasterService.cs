using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface IAreaOfOperationMasterService
{
    Task<IReadOnlyCollection<AreaOfOperationMasterDto>> GetAllAsync(CancellationToken cancellationToken = default);
}
