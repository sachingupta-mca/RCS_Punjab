using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class PrimaryActivityService : IPrimaryActivityService
{
    private readonly IPrimaryActivityRepository _repository;

    public PrimaryActivityService(IPrimaryActivityRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<PrimaryActivityDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var entities = await _repository.GetAllAsync(cancellationToken);
        
        return entities.Select(e => new PrimaryActivityDto
        {
            Id = e.Id,
            Name = e.Name,
            HindiName = e.HindiName,
            LocalName = e.LocalName,
            SectorOfOperation = e.SectorOfOperation
        }).ToList().AsReadOnly();
    }

    public async Task<PrimaryActivityDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        return new PrimaryActivityDto
        {
            Id = entity.Id,
            Name = entity.Name,
            HindiName = entity.HindiName,
            LocalName = entity.LocalName,
            SectorOfOperation = entity.SectorOfOperation
        };
    }

    public async Task<IReadOnlyCollection<PrimaryActivityDto>> GetBySectorOfOperationIdAsync(int sectorOfOperationId, CancellationToken cancellationToken)
    {
        var entities = await _repository.GetBySectorOfOperationIdAsync(sectorOfOperationId, cancellationToken);
        
        return entities.Select(e => new PrimaryActivityDto
        {
            Id = e.Id,
            Name = e.Name,
            HindiName = e.HindiName,
            LocalName = e.LocalName,
            SectorOfOperation = e.SectorOfOperation
        }).ToList().AsReadOnly();
    }
}
