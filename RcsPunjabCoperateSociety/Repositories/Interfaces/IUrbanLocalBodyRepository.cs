using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories;

public interface IUrbanLocalBodyRepository
{
    Task<IReadOnlyCollection<UrbanLocalBodyCategory>> GetCategoriesByStateAsync(int stateCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UrbanLocalBody>> GetLocalBodiesByCategoryAsync(int stateCode, int categoryCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UlbWard>> GetWardsByLocalBodyAsync(int localBodyCode, CancellationToken cancellationToken = default);
}
