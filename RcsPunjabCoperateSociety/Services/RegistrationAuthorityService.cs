using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class RegistrationAuthorityService : IRegistrationAuthorityService
{
    private readonly IRegistrationAuthorityRepository _repository;

    public RegistrationAuthorityService(IRegistrationAuthorityRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<RegistrationAuthorityDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var entities = await _repository.GetAllAsync(cancellationToken);
        return entities.Select(e => new RegistrationAuthorityDto
        {
            Id = e.Id,
            Name = e.Name,
            HindiName = e.HindiName,
            LocalName = e.LocalName,
            PrimaryActivityId = e.PrimaryActivityId
        }).ToList();
    }

    public async Task<RegistrationAuthorityDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity == null) return null;

        return new RegistrationAuthorityDto
        {
            Id = entity.Id,
            Name = entity.Name,
            HindiName = entity.HindiName,
            LocalName = entity.LocalName,
            PrimaryActivityId = entity.PrimaryActivityId
        };
    }

    public async Task<IReadOnlyCollection<RegistrationAuthorityDto>> GetByPrimaryActivityIdAsync(int primaryActivityId, CancellationToken cancellationToken)
    {
        var entities = await _repository.GetByPrimaryActivityIdAsync(primaryActivityId, cancellationToken);
        return entities.Select(e => new RegistrationAuthorityDto
        {
            Id = e.Id,
            Name = e.Name,
            HindiName = e.HindiName,
            LocalName = e.LocalName,
            PrimaryActivityId = e.PrimaryActivityId
        }).ToList();
    }
}
