using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    public class AuditTypesMasterController : ControllerBase
    {
        private readonly IAuditTypeMasterService _service;

        public AuditTypesMasterController(IAuditTypeMasterService service)
        {
            _service = service;
        }

        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<AuditTypeMasterDto>), 200)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _service.GetAllAsync();
            return Ok(result);
        }
    }
}
