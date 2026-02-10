using System.Collections.Generic;
using System.Linq;
using System.Text.Json; // Crucial for converting the string back to JSON
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class AuditSocietyQuestionnaireService : IAuditSocietyQuestionnaireService
{
    private readonly IAuditSocietyQuestionnaireRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<AuditSocietyQuestionnaireService> _logger;

    public AuditSocietyQuestionnaireService(
        IAuditSocietyQuestionnaireRepository repository,
        IMapper mapper,
        ILogger<AuditSocietyQuestionnaireService> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<AuditSocietyQuestionnaireDto>> GetByAuditCalendarIdAsync(Guid auditCalendarId, CancellationToken cancellationToken)
    {
        var records = await _repository.GetByAuditCalendarIdAsync(auditCalendarId, cancellationToken);

        var dtos = records.Select(record => new AuditSocietyQuestionnaireDto
        {
            Id = record.Id,
            SocietyTypeId = record.SocietyTypeId,
            Question = string.IsNullOrEmpty(record.Question) 
                ? null 
                : JsonSerializer.Deserialize<object>(record.Question),
            CreatedAt = record.CreatedAt
        }).ToList();

        return dtos;
    }
}