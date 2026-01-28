using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models.Societies;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface ISocietyMasterRepository
{
    Task<Guid> UpsertFromApplicationAsync(
        Guid applicationId,
        DateTime registrationDate,
        Guid actorUserId,
        SocietyCertificateInfo? certificate,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<SocietySummaryDto>> GetSocietiesForUserAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<SocietySummaryDto>> GetAllSocietiesAsync(
        string? search,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<SocietySummaryDto>> GetSocietiesForInspectorAsync(
        Guid userId,
        CancellationToken cancellationToken);    
}
