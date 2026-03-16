using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models.Societies;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class SocietyMasterService : ISocietyMasterService
{
    private readonly ISocietyMasterRepository _repository;

    public SocietyMasterService(ISocietyMasterRepository repository)
    {
        _repository = repository;
    }

    public Task<Guid> UpsertFromApplicationAsync(
        Guid applicationId,
        DateTime registrationDate,
        Guid actorUserId,
        SocietyCertificateInfo? certificate,
        CancellationToken cancellationToken)
    {
        return _repository.UpsertFromApplicationAsync(applicationId, registrationDate, actorUserId, certificate, cancellationToken);
    }

    public Task<IReadOnlyCollection<SocietySummaryDto>> GetSocietiesForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return _repository.GetSocietiesForUserAsync(userId, cancellationToken);
    }

    public Task<IReadOnlyCollection<SocietySummaryDto>> GetAllSocietiesAsync(
        string? search,
        CancellationToken cancellationToken)
    {
        return _repository.GetAllSocietiesAsync(search, cancellationToken);
    }

    public Task<IReadOnlyCollection<SocietySummaryDto>> GetSocietiesForInspectorAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return _repository.GetSocietiesForInspectorAsync(userId, cancellationToken);
    }
}
