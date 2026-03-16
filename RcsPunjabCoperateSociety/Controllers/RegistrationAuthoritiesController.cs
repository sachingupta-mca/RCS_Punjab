using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RegistrationAuthoritiesController : ControllerBase
{
    private readonly IRegistrationAuthorityService _service;

    public RegistrationAuthoritiesController(IRegistrationAuthorityService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<RegistrationAuthorityDto>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var records = await _service.GetAllAsync(cancellationToken);
        return Ok(records);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RegistrationAuthorityDto>> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var record = await _service.GetByIdAsync(id, cancellationToken);
        if (record is null)
        {
            return NotFound();
        }

        return Ok(record);
    }

    [HttpGet("ByPrimaryActivity/{primaryActivityId:int}")]
    public async Task<ActionResult<IReadOnlyCollection<RegistrationAuthorityDto>>> GetByPrimaryActivityIdAsync(int primaryActivityId, CancellationToken cancellationToken)
    {
        var records = await _service.GetByPrimaryActivityIdAsync(primaryActivityId, cancellationToken);
        return Ok(records);
    }
}
