using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuditFeeController : ControllerBase
    {
        private readonly IAuditFeeService _service;
        private readonly ILogger<AuditCalendarManagementController> _logger;
        public AuditFeeController(IAuditFeeService service, ILogger<AuditCalendarManagementController> logger)
        {
            _service = service;
            _logger = logger;
        }
        [HttpGet("task/{auditId}")]
        public async Task<IActionResult> GetAuditFeeTask(long UserSocietyId, long auditId)
        {
            var result = await _service.GetAuditFeeTaskAsync(UserSocietyId, auditId);
            return Ok(result);
        }
     
        [HttpPost("initiate")]
        public async Task<IActionResult> InitiatePayment([FromBody] InitiateAuditFeePaymentDto dto)
        {
            var paymentId = await _service.InitiatePaymentAsync(dto);
            return Ok(new { PaymentId = paymentId });
        }

        [HttpPost("confirm")]
        public async Task<IActionResult> ConfirmPayment([FromBody] AuditFeePaymentCallbackDto dto)
        {
            var receipt = await _service.ConfirmPaymentAsync(dto);
            return Ok(receipt);
        }
    }
}
