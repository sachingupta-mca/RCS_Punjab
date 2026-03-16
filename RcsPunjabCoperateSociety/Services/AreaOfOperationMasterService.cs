using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class AreaOfOperationMasterService : IAreaOfOperationMasterService
{
    private readonly IAreaOfOperationMasterRepository _repository;

    public AreaOfOperationMasterService(IAreaOfOperationMasterRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<AreaOfOperationMasterDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _repository.GetAllAsync(cancellationToken);
        return entities.Select(e => new AreaOfOperationMasterDto
        {
            Id = e.Id,
            Name = e.Name,
            LocationType = e.LocationType
        }).ToList().AsReadOnly();
    }
}
