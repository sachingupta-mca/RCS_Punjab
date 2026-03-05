using System.Text;
using System.Text.Json;
using PaymentGatewayService.Interface;
using PaymentGatewayService.Models;

namespace PaymentGatewayService.Services;

public sealed class SbiepayGateway : IPaymentGateway
{
    private readonly HttpClient _http;
    private readonly string _merchantId;
    private readonly string _merchantKey;
    private readonly IPaymentRepository _repo;

    public SbiepayGateway(HttpClient http, string merchantId, string merchantKey, IPaymentRepository repo)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _merchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        _merchantKey = merchantKey ?? throw new ArgumentNullException(nameof(merchantKey));
        _repo = repo;
    }


    private async Task<JsonDocument> CreateTransactionAsync(decimal amount, string orderId, CancellationToken ct = default)
    {
        try
        {
            var payload = new Dictionary<string, object>
            {
                ["merchantId"] = _merchantId,
                ["amount"] = amount,
                ["orderId"] = orderId
            };                                           

            using var content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json"
            );

            using var res = await _http.PostAsync("createTransaction", content, ct);
            res.EnsureSuccessStatusCode();

            using var stream = await res.Content.ReadAsStreamAsync(ct);
            return await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"CreateTransactionAsync Error → {ex.Message}");
            throw;
        }
    }

    public async Task<object> CreatePayment(PaymentRequest request)
    {
        string? txId = null;
        string? redirect = null;

        try
        {
            var doc = await CreateTransactionAsync(request.Amount, request.OrderId);

            txId = doc.RootElement.GetProperty("transactionId").GetString();
            redirect = doc.RootElement.GetProperty("redirectUrl").GetString();

            await _repo.InsertPaymentLogAsync(new PaymentLog
            {
                PaymentId = Guid.NewGuid(),
                OrderId = request.OrderId,
                UserId = request.UserId,
                Amount = request.Amount,
                PaymentMethod = request.PaymentMethod,
                TransactionId = txId,
                PaymentGateway = "SBIEPAY",
                Currency = "INR",
                PaymentDate = DateTime.UtcNow,
                PaymentStatus = "PENDING",
                CreatedDate = DateTime.UtcNow
            });
        }
        catch
        {
            await _repo.InsertPaymentLogAsync(new PaymentLog
            {
                PaymentId = Guid.NewGuid(),
                OrderId = request.OrderId,
                UserId = request.UserId,
                Amount = request.Amount,
                PaymentMethod = request.PaymentMethod,
                TransactionId = txId,
                PaymentGateway = "SBIEPAY",
                Currency = "INR",
                PaymentDate = DateTime.UtcNow,
                PaymentStatus = "ERROR",
                CreatedDate = DateTime.UtcNow
            });

            throw;
        }

        return new
        {
            gateway = "SBIEpay",
            transactionId = txId,
            redirectUrl = redirect
        };
    }

    private bool VerifySignature(string data, string signature)
    {
        try
        {
            using var sha = new System.Security.Cryptography.HMACSHA256(
                Encoding.UTF8.GetBytes(_merchantKey)
            );

            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(data));
            var computed = Convert.ToHexString(hash).ToLowerInvariant();

            return computed.Equals(signature, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"VerifySignature Error → {ex.Message}");
            return false;
        }
    }

    public async Task<bool> VerifyPayment(object verifyPayload)
    {
        string? data = null;
        string? signature = null;
        string? txId = null;

        try
        {
            if (verifyPayload is JsonElement je && je.ValueKind == JsonValueKind.Object)
            {
                je.TryGetProperty("data", out var d);
                data = d.GetString();

                je.TryGetProperty("signature", out var s);
                signature = s.GetString();
            }

            if (string.IsNullOrEmpty(data) || string.IsNullOrEmpty(signature))
                return false;

            var ok = VerifySignature(data, signature);

            using (var jd = JsonDocument.Parse(data))
            {
                if (jd.RootElement.TryGetProperty("transactionId", out var tx))
                    txId = tx.GetString();
            }

            await _repo.UpdatePaymentStatusAsync(new PaymentLogUpdate
            {
                TransactionId = txId,
                Status = ok ? "SUCCESS" : "FAILED",
                UpdatedAt = DateTime.UtcNow
            });

            return ok;
        }
        catch
        {
            await _repo.UpdatePaymentStatusAsync(new PaymentLogUpdate
            {
                TransactionId = txId,
                Status = "ERROR",
                UpdatedAt = DateTime.UtcNow
            });

            throw;
        }
    }
}
