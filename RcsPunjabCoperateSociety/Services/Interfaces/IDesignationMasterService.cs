using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface IDesignationMasterService
{
    Task<IReadOnlyCollection<DesignationMasterDto>> GetAllAsync(CancellationToken cancellationToken = default);
}
