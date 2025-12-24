using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PaymentGatewayService.Interface;
using PaymentGatewayService.Models;

namespace PaymentGatewayService.Services;

public sealed class RazorpayGateway : IPaymentGateway
{
    private readonly HttpClient _http;
    private readonly string _key;
    private readonly string _secret;
    private readonly IConfiguration _config;
    private readonly IPaymentRepository _repo;

    public RazorpayGateway(HttpClient http, IConfiguration config, IPaymentRepository repo)
    {
        _config = config;
        _repo = repo;

        _http = http ?? throw new ArgumentNullException(nameof(http));

        _key = _config["PaymentGateways:Razorpay:KeyId"]
            ?? throw new ArgumentNullException("Razorpay KeyId missing");

        _secret = _config["PaymentGateways:Razorpay:KeySecret"]
            ?? throw new ArgumentNullException("Razorpay KeySecret missing");

        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_key}:{_secret}"));
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", auth);
    }

    private async Task<JsonDocument> CreateOrderAsync(long amountPaise, string currency, string receipt, int paymentCapture = 1, CancellationToken ct = default)
    {
        try
        {
            var payload = new Dictionary<string, object>
            {
                ["amount"] = amountPaise,
                ["currency"] = currency,
                ["receipt"] = receipt,
                ["payment_capture"] = paymentCapture
            };

            using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var res = await _http.PostAsync("orders", content, ct).ConfigureAwait(false);

            res.EnsureSuccessStatusCode();

            using var stream = await res.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            return await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"CreateOrderAsync Error → {ex.Message}");
            throw;
        }
    }

    public async Task<object> CreatePayment(PaymentRequest request)
    {
        string? orderId = null;

        try
        {
            // Razorpay expects an integer value in paise, so round before sending
            var amountPaise = (long)Math.Round(request.Amount * 100m, MidpointRounding.AwayFromZero);

            using var doc = await CreateOrderAsync(amountPaise, "INR", request.OrderId);

            orderId = doc.RootElement.GetProperty("id").GetString();

            await _repo.InsertPaymentLogAsync(new PaymentLog
            {
                PaymentId = Guid.NewGuid(),
                OrderId = request.OrderId,
                UserId = request.UserId,
                Amount = request.Amount,
                PaymentMethod = request.PaymentMethod,
                TransactionId = orderId,
                PaymentGateway = "RAZORPAY",
                Currency = "INR",
                PaymentDate = DateTime.UtcNow,
                PaymentStatus = "PENDING",
                CreatedDate = DateTime.UtcNow,
                SocietyID = request.SocietyID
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
                TransactionId = orderId,
                PaymentGateway = "RAZORPAY",
                Currency = "INR",
                PaymentDate = DateTime.UtcNow,
                PaymentStatus = "ERROR",
                CreatedDate = DateTime.UtcNow
            });

            throw;
        }

        return new
        {
            gateway = "Razorpay",
            transactionId = orderId,
            key = _key
        };
    }

    private bool VerifySignature(string orderId, string paymentId, string signature)
    {
        try
        {
            var payload = $"{orderId}|{paymentId}";

            using var sha = new HMACSHA256(Encoding.UTF8.GetBytes(_secret));
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));

            var computed = Convert.ToHexString(hash).ToLowerInvariant();

            return string.Equals(computed, signature, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"VerifySignature Error → {ex.Message}");
            return false;
        }
    }

    public async Task<bool> VerifyPayment(object verifyPayload)
    {
        string? orderId = null;
        string? paymentId = null;
        string? signature = null;

        try
        {
            if (verifyPayload is JsonElement je && je.ValueKind == JsonValueKind.Object)
            {
                if (je.TryGetProperty("razorpay_order_id", out var o) && o.ValueKind == JsonValueKind.String)
                    orderId = o.GetString();

                if (je.TryGetProperty("razorpay_payment_id", out var p) && p.ValueKind == JsonValueKind.String)
                    paymentId = p.GetString();

                if (je.TryGetProperty("razorpay_signature", out var s) && s.ValueKind == JsonValueKind.String)
                    signature = s.GetString();
            }

            if (string.IsNullOrEmpty(orderId) ||
                string.IsNullOrEmpty(paymentId) ||
                string.IsNullOrEmpty(signature))
            {
                return false;
            }

            var ok = VerifySignature(orderId, paymentId, signature);

            await _repo.UpdatePaymentStatusAsync(new PaymentLogUpdate
            {
                TransactionId = orderId,
                Status = ok ? "SUCCESS" : "FAILED",
                UpdatedAt = DateTime.UtcNow
            });

            return ok;
        }
        catch
        {
            await _repo.UpdatePaymentStatusAsync(new PaymentLogUpdate
            {
                TransactionId = orderId,
                Status = "ERROR",
                UpdatedAt = DateTime.UtcNow
            });

            throw;
        }
    }
}
