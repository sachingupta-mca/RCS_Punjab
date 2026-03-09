using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PrimaryActivitiesController : ControllerBase
{
    private readonly IPrimaryActivityService _service;

    public PrimaryActivitiesController(IPrimaryActivityService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<PrimaryActivityDto>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var records = await _service.GetAllAsync(cancellationToken);
        return Ok(records);
    }

    [HttpGet("{id:int}", Name = "GetPrimaryActivityById")]
    public async Task<ActionResult<PrimaryActivityDto>> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var record = await _service.GetByIdAsync(id, cancellationToken);
        if (record is null)
        {
            return NotFound();
        }

        return Ok(record);
    }
    [HttpGet("BySector/{sectorOfOperationId:int}")]
    public async Task<ActionResult<IReadOnlyCollection<PrimaryActivityDto>>> GetBySectorOfOperationIdAsync(int sectorOfOperationId, CancellationToken cancellationToken)
    {
        var records = await _service.GetBySectorOfOperationIdAsync(sectorOfOperationId, cancellationToken);
        return Ok(records);
    }
}
