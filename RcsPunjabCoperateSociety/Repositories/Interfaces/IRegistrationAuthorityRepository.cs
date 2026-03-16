using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface IRegistrationAuthorityRepository
{
    Task<IReadOnlyCollection<RegistrationAuthority>> GetAllAsync(CancellationToken cancellationToken);
    Task<RegistrationAuthority?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<RegistrationAuthority>> GetByPrimaryActivityIdAsync(int primaryActivityId, CancellationToken cancellationToken);
}
