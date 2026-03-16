using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AreaOfOperationsMasterController : ControllerBase
{
    private readonly IAreaOfOperationMasterService _service;

    public AreaOfOperationsMasterController(IAreaOfOperationMasterService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<AreaOfOperationMasterDto>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var records = await _service.GetAllAsync(cancellationToken);
        return Ok(records);
    }
}
