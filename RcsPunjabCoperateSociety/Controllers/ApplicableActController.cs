using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApplicableActController : ControllerBase
{
    private readonly IApplicableActService _applicableActService;

    public ApplicableActController(IApplicableActService applicableActService)
    {
        _applicableActService = applicableActService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<ApplicableActDto>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var acts = await _applicableActService.GetAllAsync(cancellationToken);
        return Ok(acts);
    }

    [HttpGet("{actId:int}", Name = "GetApplicableActById")]
    public async Task<ActionResult<ApplicableActDto>> GetByIdAsync(int actId, CancellationToken cancellationToken)
    {
        var act = await _applicableActService.GetByIdAsync(actId, cancellationToken);
        if (act is null)
        {
            return NotFound();
        }

        return Ok(act);
    }

    [HttpPost]
    public async Task<ActionResult<ApplicableActDto>> CreateAsync(
        [FromBody] ApplicableActCreateRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _applicableActService.CreateAsync(request, cancellationToken);
        return CreatedAtRoute("GetApplicableActById", new { actId = created.ActId }, created);
    }

    [HttpPut("{actId:int}")]
    public async Task<ActionResult<ApplicableActDto>> UpdateAsync(
        int actId,
        [FromBody] ApplicableActUpdateRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _applicableActService.UpdateAsync(actId, request, cancellationToken);
        if (updated is null)
        {
            return NotFound();
        }

        return Ok(updated);
    }

    [HttpDelete("{actId:int}")]
    public async Task<IActionResult> DeleteAsync(int actId, CancellationToken cancellationToken)
    {
        var deleted = await _applicableActService.DeleteAsync(actId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
