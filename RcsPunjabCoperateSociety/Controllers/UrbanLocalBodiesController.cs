using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services;

namespace RcsPunjabCoperateSociety.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UrbanLocalBodiesController : ControllerBase
{
    private readonly IUrbanLocalBodyService _service;

    public UrbanLocalBodiesController(IUrbanLocalBodyService service)
    {
        _service = service;
    }

    [HttpGet("Categories/ByState/{stateCode:int}")]
    public async Task<ActionResult<IReadOnlyCollection<UrbanLocalBodyCategoryDto>>> GetCategoriesByStateAsync(int stateCode, CancellationToken cancellationToken)
    {
        var records = await _service.GetCategoriesByStateAsync(stateCode, cancellationToken);
        return Ok(records);
    }

    [HttpGet("ByState/{stateCode:int}/ByCategory/{categoryCode:int}")]
    public async Task<ActionResult<IReadOnlyCollection<UrbanLocalBodyDto>>> GetLocalBodiesByCategoryAsync(int stateCode, int categoryCode, CancellationToken cancellationToken)
    {
        var records = await _service.GetLocalBodiesByCategoryAsync(stateCode, categoryCode, cancellationToken);
        return Ok(records);
    }

    [HttpGet("Wards/ByLocalBody/{localBodyCode:int}")]
    public async Task<ActionResult<IReadOnlyCollection<UlbWardDto>>> GetWardsByLocalBodyAsync(int localBodyCode, CancellationToken cancellationToken)
    {
        var records = await _service.GetWardsByLocalBodyAsync(localBodyCode, cancellationToken);
        return Ok(records);
    }
}
