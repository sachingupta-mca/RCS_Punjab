using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class SectorOperationService : ISectorOperationService
{
    private readonly ISectorOperationRepository _repository;

    public SectorOperationService(ISectorOperationRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<SectorOperationDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var entities = await _repository.GetAllAsync(cancellationToken);
        return entities.Select(e => new SectorOperationDto
        {
            Id = e.Id,
            Name = e.Name,
            HindiName = e.HindiName,
            LocalName = e.LocalName
        }).ToList();
    }

    public async Task<SectorOperationDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity == null) return null;

        return new SectorOperationDto
        {
            Id = entity.Id,
            Name = entity.Name,
            HindiName = entity.HindiName,
            LocalName = entity.LocalName
        };
    }
}
