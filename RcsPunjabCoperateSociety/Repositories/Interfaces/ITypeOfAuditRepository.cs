using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface ITypeOfAuditRepository
{
    Task<IReadOnlyCollection<TypeOfAudit>> GetAllAsync(CancellationToken cancellationToken);
    Task<TypeOfAudit> CreateAsync(TypeOfAudit typeOfAudit, CancellationToken cancellationToken);
}
