using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface IApplicableActRepository
{
    Task<IReadOnlyCollection<ApplicableAct>> GetAllAsync(CancellationToken cancellationToken);
    Task<ApplicableAct?> GetByIdAsync(int actId, CancellationToken cancellationToken);
    Task<ApplicableAct> CreateAsync(ApplicableAct act, CancellationToken cancellationToken);
    Task<ApplicableAct?> UpdateAsync(ApplicableAct act, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int actId, CancellationToken cancellationToken);
}
