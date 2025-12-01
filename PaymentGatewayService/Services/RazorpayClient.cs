using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PaymentGatewayService.Services;

public sealed class RazorpayClient
{
    private readonly HttpClient _http;
    private readonly string _key;
    private readonly string _secret;

    public RazorpayClient(HttpClient http, string key, string secret)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _key = key ?? throw new ArgumentNullException(nameof(key));
        _secret = secret ?? throw new ArgumentNullException(nameof(secret));

        // Basic auth header required by Razorpay REST API
        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_key}:{_secret}"));
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", auth);
    }

    public async Task<JsonDocument> CreateOrderAsync(int amountInPaise, string currency, string receipt, int paymentCapture = 1, CancellationToken ct = default)
    {
        var payload = new Dictionary<string, object>
        {
            ["amount"] = amountInPaise,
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

    public bool VerifySignature(string orderId, string paymentId, string signature)
    {
        // Razorpay signature is HMAC_SHA256("orderId|paymentId", secret)
        var payload = $"{orderId}|{paymentId}";
        using var sha = new HMACSHA256(Encoding.UTF8.GetBytes(_secret));
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        var computed = Convert.ToHexString(hash).ToLowerInvariant();
        return string.Equals(computed, signature, StringComparison.OrdinalIgnoreCase);
    }
}