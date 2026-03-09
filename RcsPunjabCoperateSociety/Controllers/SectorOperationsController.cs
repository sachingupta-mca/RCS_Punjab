using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SectorOperationsController : ControllerBase
{
    private readonly ISectorOperationService _service;

    public SectorOperationsController(ISectorOperationService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<SectorOperationDto>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var records = await _service.GetAllAsync(cancellationToken);
        return Ok(records);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SectorOperationDto>> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var record = await _service.GetByIdAsync(id, cancellationToken);
        if (record is null)
        {
            return NotFound();
        }

        return Ok(record);
    }
}
