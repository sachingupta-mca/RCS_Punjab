using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuditReportsController : ControllerBase
    {
        private readonly IAuditReportService _service;
        private readonly ILogger<AuditCalendarManagementController> _logger;
        public AuditReportsController(IAuditReportService service, ILogger<AuditCalendarManagementController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpPost("Financials")]
        public async Task<ActionResult> SaveFinancialsAsync(
            [FromBody] AuditFinancialsUpdateDto request, 
            CancellationToken cancellationToken)
        {
            await _service.SaveFinancialsAsync(request, cancellationToken);
            return Ok(new { message = "Financials saved successfully" });
        }


       
    }
}
