using AutoMapper;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class TypeOfSocietyService : ITypeOfSocietyService
{
    private readonly ITypeOfSocietyRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<TypeOfSocietyService> _logger;

    public TypeOfSocietyService(
        ITypeOfSocietyRepository repository,
        IMapper mapper,
        ILogger<TypeOfSocietyService> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<TypeOfSocietyDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var records = await _repository.GetAllAsync(cancellationToken);
        return records.Select(_mapper.Map<TypeOfSocietyDto>).ToList();
    }

    public async Task<TypeOfSocietyDto?> GetByIdAsync(int typeId, CancellationToken cancellationToken)
    {
        var record = await _repository.GetByIdAsync(typeId, cancellationToken);
        return record is null ? null : _mapper.Map<TypeOfSocietyDto>(record);
    }

    public async Task<TypeOfSocietyDto> CreateAsync(TypeOfSocietyCreateRequestDto request, CancellationToken cancellationToken)
    {
        var model = _mapper.Map<TypeOfSociety>(request);
        var created = await _repository.CreateAsync(model, cancellationToken);
        _logger.LogInformation("Created type of society {TypeId}", created.TypeId);
        return _mapper.Map<TypeOfSocietyDto>(created);
    }

    public async Task<TypeOfSocietyDto?> UpdateAsync(int typeId, TypeOfSocietyUpdateRequestDto request, CancellationToken cancellationToken)
    {
        var model = _mapper.Map<TypeOfSociety>(request);
        model.TypeId = typeId;
        var updated = await _repository.UpdateAsync(model, cancellationToken);
        if (updated is null)
        {
            return null;
        }

        _logger.LogInformation("Updated type of society {TypeId}", updated.TypeId);
        return _mapper.Map<TypeOfSocietyDto>(updated);
    }

    public async Task<bool> DeleteAsync(int typeId, CancellationToken cancellationToken)
    {
        var deleted = await _repository.DeleteAsync(typeId, cancellationToken);
        if (deleted)
        {
            _logger.LogInformation("Deleted type of society {TypeId}", typeId);
        }
        return deleted;
    }
}
