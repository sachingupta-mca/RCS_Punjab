using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[Route("api/[controller]")]
[ApiController]
public class DesignationsMasterController : ControllerBase
{
    private readonly IDesignationMasterService _service;

    public DesignationsMasterController(IDesignationMasterService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<DesignationMasterDto>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var records = await _service.GetAllAsync(cancellationToken);
        return Ok(records);
    }
}
