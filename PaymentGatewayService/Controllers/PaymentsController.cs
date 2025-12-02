using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaymentGatewayService.Enums;
using PaymentGatewayService.Interface;
using PaymentGatewayService.Models;
using PaymentGatewayService.Services;

namespace PaymentGatewayService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentGatewayFactory _factory;
    private readonly IPaymentRepository _repo;

    public PaymentsController(IPaymentGatewayFactory factory, IPaymentRepository repo)
    {
        _factory = factory;
        _repo = repo;
    }

    /// <summary>
    /// this endpoint creates a payment request using the specified payment gateway.
    /// </summary>
    /// <param name="request"></param>
    /// <returns></returns>
    [HttpPost("CreatePayment")]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] PaymentRequest request)
    {
        var userId = User.FindFirst("sub")?.Value;
        if (userId == null)
            return Unauthorized("User ID missing from token.");

        Console.WriteLine($"Payment initiated by User: {userId}");

        try
        {
            var gateway = _factory.Get(request.Gateway);
            if (gateway == null) return BadRequest("Invalid payment gateway.");

            var result = await gateway.CreatePayment(request).ConfigureAwait(false);

            return Ok(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Create Payment Error → {ex.Message}");

            return StatusCode(500, new
            {
                success = false,
                message = "Failed to create payment.",
                error = ex.Message
            });
        }
    }

    /// <summary>
    /// this endpoint verifies a payment status using the specified payment gateway.
    /// </summary>
    /// <param name="gateway"></param>
    /// <param name="payload"></param>
    /// <returns></returns>
    [HttpPost("verify/{gateway}")]
    [Authorize]
    public async Task<IActionResult> Verify(string gateway, [FromBody] object payload)
    {
        try
        {
            var userId = User.FindFirst("sub")?.Value ?? User.FindFirst("userId")?.Value;

            if (userId == null)
                return Unauthorized("Invalid or missing user identity in token.");

            Console.WriteLine($"Payment verification requested by User: {userId}");

            if (!Enum.TryParse<PaymentGateway>(gateway, true, out var gw))
                return BadRequest("Unknown payment gateway.");

            var client = _factory.Get(gw);
            if (client == null)
                return BadRequest("Payment gateway client not found.");

            var ok = await client.VerifyPayment(payload).ConfigureAwait(false);

            return Ok(new
            {
                success = ok,
                message = ok
                    ? "Payment verified successfully."
                    : "Payment verification failed.",
                verifiedBy = userId
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Verify Payment Error → {ex.Message}");

            return StatusCode(500, new
            {
                success = false,
                message = "Failed to verify payment.",
                error = ex.Message
            });
        }
    }

    [HttpGet("PaymentDetails")]
    public async Task<IActionResult> GetMyPayments(string userId)
    {
        //var userId = User.FindFirst("sub")?.Value ?? User.FindFirst("userId")?.Value;

        //if (userId == null)
        //    return Unauthorized("Invalid or missing user identity in token.");

        var data = await _repo.GetPaymentsDetails(userId);

        return Ok(new
        {
            userId,
            count = data.Count,
            payments = data
        });
    }

}
