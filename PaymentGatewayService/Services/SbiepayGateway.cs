using PaymentGatewayService.Interface;
using PaymentGatewayService.Models;
using System.Text.Json;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using PaymentGatewayService.Interface;
using PaymentGatewayService.Models;

namespace PaymentGatewayService.Services;

public class SbiepayGateway : IPaymentGateway
{
    private readonly SbiepayClient _client;

    public SbiepayGateway(SbiepayClient client)
    {
        _client = client;
    }

    public async Task<object> CreatePayment(PaymentRequest request)
    {
        var doc = await _client.CreateTransactionAsync(request.Amount, request.OrderId).ConfigureAwait(false);

        var txId = doc.RootElement.TryGetProperty("transactionId", out var t) ? t.GetString() : null;
        var redirect = doc.RootElement.TryGetProperty("redirectUrl", out var r) ? r.GetString() : null;

        return new
        {
            gateway = "SBIEpay",
            transactionId = txId,
            redirectUrl = redirect
        };
    }

    public Task<bool> VerifyPayment(object verifyPayload)
    {
        string? data = null;
        string? signature = null;

        if (verifyPayload is Dictionary<string, string> dict)
        {
            dict.TryGetValue("data", out data);
            dict.TryGetValue("signature", out signature);
        }
        else if (verifyPayload is JsonElement je && je.ValueKind == JsonValueKind.Object)
        {
            if (je.TryGetProperty("data", out var d) && d.ValueKind == JsonValueKind.String) data = d.GetString();
            if (je.TryGetProperty("signature", out var s) && s.ValueKind == JsonValueKind.String) signature = s.GetString();
        }
        else if (verifyPayload is JsonDocument jd)
        {
            var root = jd.RootElement;
            if (root.TryGetProperty("data", out var d) && d.ValueKind == JsonValueKind.String) data = d.GetString();
            if (root.TryGetProperty("signature", out var s) && s.ValueKind == JsonValueKind.String) signature = s.GetString();
        }
        else if (verifyPayload is string raw)
        {
            try
            {
                using var parsed = JsonDocument.Parse(raw);
                var root = parsed.RootElement;
                if (root.TryGetProperty("data", out var d) && d.ValueKind == JsonValueKind.String) data = d.GetString();
                if (root.TryGetProperty("signature", out var s) && s.ValueKind == JsonValueKind.String) signature = s.GetString();
            }
            catch
            {
            }
        }

        if (string.IsNullOrEmpty(data) || string.IsNullOrEmpty(signature))
        {
            return Task.FromResult(false);
        }

        var ok = _client.VerifySignature(data!, signature!);
        return Task.FromResult(ok);
    }
}