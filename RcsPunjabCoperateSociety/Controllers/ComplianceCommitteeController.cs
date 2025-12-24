using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ComplianceCommitteeController : ControllerBase
    {
        private readonly ICommitteeService _service;

        public ComplianceCommitteeController(ICommitteeService service)
        {
            _service = service;
        }

        [HttpPost("generate")]
        public async Task<IActionResult> Generate(CommitteeCreateRequestDto dto)
        {
            var result = await _service.GenerateCommittee(dto.SocietyId);
            return Ok(result);
        }
    }
}
