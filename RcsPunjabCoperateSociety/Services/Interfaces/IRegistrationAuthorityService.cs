using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface IRegistrationAuthorityService
{
    Task<IReadOnlyCollection<RegistrationAuthorityDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<RegistrationAuthorityDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<RegistrationAuthorityDto>> GetByPrimaryActivityIdAsync(int primaryActivityId, CancellationToken cancellationToken);
}
