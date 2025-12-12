using System.Collections.Generic;
using System.Linq;
using AutoMapper;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class ApplicableActService : IApplicableActService
{
    private readonly IApplicableActRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<ApplicableActService> _logger;

    public ApplicableActService(
        IApplicableActRepository repository,
        IMapper mapper,
        ILogger<ApplicableActService> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<ApplicableActDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var records = await _repository.GetAllAsync(cancellationToken);
        return records.Select(_mapper.Map<ApplicableActDto>).ToList();
    }

    public async Task<ApplicableActDto?> GetByIdAsync(int actId, CancellationToken cancellationToken)
    {
        var record = await _repository.GetByIdAsync(actId, cancellationToken);
        return record is null ? null : _mapper.Map<ApplicableActDto>(record);
    }

    public async Task<ApplicableActDto> CreateAsync(ApplicableActCreateRequestDto request, CancellationToken cancellationToken)
    {
        var model = _mapper.Map<ApplicableAct>(request);
        var created = await _repository.CreateAsync(model, cancellationToken);
        _logger.LogInformation("Created applicable act {ActId}", created.ActId);
        return _mapper.Map<ApplicableActDto>(created);
    }

    public async Task<ApplicableActDto?> UpdateAsync(int actId, ApplicableActUpdateRequestDto request, CancellationToken cancellationToken)
    {
        var model = _mapper.Map<ApplicableAct>(request);
        model.ActId = actId;
        var updated = await _repository.UpdateAsync(model, cancellationToken);
        if (updated is null)
        {
            return null;
        }

        _logger.LogInformation("Updated applicable act {ActId}", updated.ActId);
        return _mapper.Map<ApplicableActDto>(updated);
    }

    public async Task<bool> DeleteAsync(int actId, CancellationToken cancellationToken)
    {
        var deleted = await _repository.DeleteAsync(actId, cancellationToken);
        if (deleted)
        {
            _logger.LogInformation("Deleted applicable act {ActId}", actId);
        }

        return deleted;
    }
}
