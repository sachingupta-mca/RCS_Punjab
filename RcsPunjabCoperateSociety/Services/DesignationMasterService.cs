using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class DesignationMasterService : IDesignationMasterService
{
    private readonly IDesignationMasterRepository _repository;

    public DesignationMasterService(IDesignationMasterRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<DesignationMasterDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _repository.GetAllAsync(cancellationToken);
        return entities.Select(e => new DesignationMasterDto
        {
            Id = e.Id,
            Name = e.Name,
            HindiName = e.HindiName,
            LocalName = e.LocalName
        }).ToList().AsReadOnly();
    }
}
