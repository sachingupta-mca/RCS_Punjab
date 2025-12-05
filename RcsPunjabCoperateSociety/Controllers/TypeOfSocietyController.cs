using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TypeOfSocietyController : ControllerBase
{
    private readonly ITypeOfSocietyService _typeOfSocietyService;

    public TypeOfSocietyController(ITypeOfSocietyService typeOfSocietyService)
    {
        _typeOfSocietyService = typeOfSocietyService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<TypeOfSocietyDto>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var records = await _typeOfSocietyService.GetAllAsync(cancellationToken);
        return Ok(records);
    }

    [HttpGet("{typeId:int}", Name = "GetTypeOfSocietyById")]
    public async Task<ActionResult<TypeOfSocietyDto>> GetByIdAsync(int typeId, CancellationToken cancellationToken)
    {
        var record = await _typeOfSocietyService.GetByIdAsync(typeId, cancellationToken);
        if (record is null)
        {
            return NotFound();
        }

        return Ok(record);
    }

    [HttpPost]
    public async Task<ActionResult<TypeOfSocietyDto>> CreateAsync(
        [FromBody] TypeOfSocietyCreateRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _typeOfSocietyService.CreateAsync(request, cancellationToken);
        return CreatedAtRoute("GetTypeOfSocietyById", new { typeId = created.TypeId }, created);
    }

    [HttpPut("{typeId:int}")]
    public async Task<ActionResult<TypeOfSocietyDto>> UpdateAsync(
        int typeId,
        [FromBody] TypeOfSocietyUpdateRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _typeOfSocietyService.UpdateAsync(typeId, request, cancellationToken);
        if (updated is null)
        {
            return NotFound();
        }

        return Ok(updated);
    }

    [HttpDelete("{typeId:int}")]
    public async Task<IActionResult> DeleteAsync(int typeId, CancellationToken cancellationToken)
    {
        var deleted = await _typeOfSocietyService.DeleteAsync(typeId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
