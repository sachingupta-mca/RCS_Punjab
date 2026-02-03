using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TypeOfAuditController : ControllerBase
{
    private readonly ITypeOfAuditService _typeOfAuditService;

    public TypeOfAuditController(ITypeOfAuditService typeOfAuditService)
    {
        _typeOfAuditService = typeOfAuditService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<TypeOfAuditDto>>> GetAllAsync(CancellationToken cancellationToken)
    {
        var records = await _typeOfAuditService.GetAllAsync(cancellationToken);
        return Ok(records);
    }

    [HttpPost]
    public async Task<ActionResult<TypeOfAuditDto>> CreateAsync(
        [FromBody] TypeOfAuditCreateRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _typeOfAuditService.CreateAsync(request, cancellationToken);
        return Ok("Audit Type Added Successfully!!!");
    }

   
}
