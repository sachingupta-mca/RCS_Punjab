using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services;

public interface IUrbanLocalBodyService
{
    Task<IReadOnlyCollection<UrbanLocalBodyCategoryDto>> GetCategoriesByStateAsync(int stateCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UrbanLocalBodyDto>> GetLocalBodiesByCategoryAsync(int stateCode, int categoryCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<UlbWardDto>> GetWardsByLocalBodyAsync(int localBodyCode, CancellationToken cancellationToken = default);
}
