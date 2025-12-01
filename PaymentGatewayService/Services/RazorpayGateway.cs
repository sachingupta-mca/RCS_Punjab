using System.Text.Json;
using PaymentGatewayService.Interface;
using PaymentGatewayService.Models;

namespace PaymentGatewayService.Services;

public class RazorpayGateway : IPaymentGateway
{
    private readonly RazorpayClient _client;
    private readonly IConfiguration _config;

    public RazorpayGateway(RazorpayClient client, IConfiguration config)
    {
        _client = client;
        _config = config;
    }

    public async Task<object> CreatePayment(PaymentRequest request)
    {
        var amountPaise = request.Amount * 100;
        var doc = await _client.CreateOrderAsync(amountPaise, "INR", request.OrderId).ConfigureAwait(false);

        var orderId = doc.RootElement.GetProperty("id").GetString();
        var key = _config["PaymentGateways:Razorpay:KeyId"];

        return new
        {
            gateway = "Razorpay",
            orderId,
            key
        };
    }

    public Task<bool> VerifyPayment(object verifyPayload)
    {
        var model = verifyPayload as RazorpayVerifyRequest;
        if (model == null) return Task.FromResult(false);

        var ok = _client.VerifySignature(model.razorpay_order_id, model.razorpay_payment_id, model.razorpay_signature);
        return Task.FromResult(ok);
    }
}