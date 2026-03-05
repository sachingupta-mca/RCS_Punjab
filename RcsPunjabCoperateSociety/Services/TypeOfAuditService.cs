using AutoMapper;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class TypeOfAuditService : ITypeOfAuditService
{
    private readonly ITypeOfAuditRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<TypeOfAuditService> _logger;

    public TypeOfAuditService(
        ITypeOfAuditRepository repository,
        IMapper mapper,
        ILogger<TypeOfAuditService> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<TypeOfAuditDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var records = await _repository.GetAllAsync(cancellationToken);
        return records.Select(_mapper.Map<TypeOfAuditDto>).ToList();
    }

    public async Task<TypeOfAuditDto> CreateAsync(TypeOfAuditCreateRequestDto request, CancellationToken cancellationToken)
    {
        var model = _mapper.Map<TypeOfAudit>(request);
        var created = await _repository.CreateAsync(model, cancellationToken);
        _logger.LogInformation("Created type of audit {TypeId}", created.TypeId);
        return _mapper.Map<TypeOfAuditDto>(created);
    }

}
