using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditSocietyQuestionnaireController : ControllerBase
{
    private readonly IAuditSocietyQuestionnaireService _service;

    public AuditSocietyQuestionnaireController(IAuditSocietyQuestionnaireService service)
    {
        _service = service;
    }

    [HttpGet("{auditId}")]
    public async Task<ActionResult<IReadOnlyCollection<AuditSocietyQuestionnaireDto>>> GetByAuditIdAsync(
        [FromRoute] Guid auditId, 
        CancellationToken cancellationToken)
    {
        var records = await _service.GetByAuditCalendarIdAsync(auditId, cancellationToken);
        return Ok(records);
    }
}