using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Repositories;

namespace RcsPunjabCoperateSociety.Services;

public class UrbanLocalBodyService : IUrbanLocalBodyService
{
    private readonly IUrbanLocalBodyRepository _repository;

    public UrbanLocalBodyService(IUrbanLocalBodyRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<UrbanLocalBodyCategoryDto>> GetCategoriesByStateAsync(int stateCode, CancellationToken cancellationToken = default)
    {
        var entities = await _repository.GetCategoriesByStateAsync(stateCode, cancellationToken);
        return entities.Select(e => new UrbanLocalBodyCategoryDto
        {
            LocalbodyTypeCode = e.LocalbodyTypeCode,
            LocalbodyTypeName = e.LocalbodyTypeName,
            LocalbodyTypeNameHindi = e.LocalbodyTypeNameHindi,
            LocalbodyTypeNameLocalLang = e.LocalbodyTypeNameLocalLang
        }).ToList().AsReadOnly();
    }

    public async Task<IReadOnlyCollection<UrbanLocalBodyDto>> GetLocalBodiesByCategoryAsync(int stateCode, int categoryCode, CancellationToken cancellationToken = default)
    {
        var entities = await _repository.GetLocalBodiesByCategoryAsync(stateCode, categoryCode, cancellationToken);
        return entities.Select(e => new UrbanLocalBodyDto
        {
            LocalbodyCode = e.LocalbodyCode,
            LocalBodyName = e.LocalBodyName,
            LocalBodyNameHindi = e.LocalBodyNameHindi,
            LocalBodyNameLocalLang = e.LocalBodyNameLocalLang,
            LocalbodyTypeCode = e.LocalbodyTypeCode
        }).ToList().AsReadOnly();
    }

    public async Task<IReadOnlyCollection<UlbWardDto>> GetWardsByLocalBodyAsync(int localBodyCode, CancellationToken cancellationToken = default)
    {
        var entities = await _repository.GetWardsByLocalBodyAsync(localBodyCode, cancellationToken);
        return entities.Select(e => new UlbWardDto
        {
            WardCode = e.WardCode,
            WardName = e.WardName,
            WardNameHindi = e.WardNameHindi,
            WardNameLocal = e.WardNameLocal,
            LocalBodyCode = e.LocalBodyCode
        }).ToList().AsReadOnly();
    }
}
