using Microsoft.AspNetCore.Mvc;
using PaymentGatewayService.Interface;
using PaymentGatewayService.Models;
using PaymentGatewayService.Services;
using PaymentGatewayService.Enums;

namespace PaymentGatewayService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentGatewayFactory _factory;

    public PaymentsController(IPaymentGatewayFactory factory)
    {
        _factory = factory;
    }

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] PaymentRequest request)
    {
        var gateway = _factory.Get(request.Gateway);
        var result = await gateway.CreatePayment(request).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpPost("verify/{gateway}")]
    public async Task<IActionResult> Verify(string gateway, [FromBody] object payload)
    {
        if (!Enum.TryParse<PaymentGateway>(gateway, true, out var gw)) return BadRequest("Unknown gateway");
        var client = _factory.Get(gw);
        var ok = await client.VerifyPayment(payload).ConfigureAwait(false);
        return Ok(new { success = ok });
    }
}