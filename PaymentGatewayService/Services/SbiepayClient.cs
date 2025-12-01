using System.Text;
using System.Text.Json;

namespace PaymentGatewayService.Services;

public sealed class SbiepayClient
{
    private readonly HttpClient _http;
    private readonly string _merchantId;
    private readonly string _merchantKey;

    public SbiepayClient(HttpClient http, string merchantId, string merchantKey)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _merchantId = merchantId ?? throw new ArgumentNullException(nameof(merchantId));
        _merchantKey = merchantKey ?? throw new ArgumentNullException(nameof(merchantKey));
    }

    public async Task<JsonDocument> CreateTransactionAsync(int amount, string orderId, CancellationToken ct = default)
    {
        // Replace payload / endpoint with the real SBIEpay contract 
        var payload = new Dictionary<string, object>
        {
            ["merchantId"] = _merchantId,
            ["amount"] = amount,
            ["orderId"] = orderId
        };

        using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var res = await _http.PostAsync("createTransaction", content, ct).ConfigureAwait(false);
        res.EnsureSuccessStatusCode();
        using var stream = await res.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        return await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);
    }

    public bool VerifySignature(string data, string signature)
    {
        // Example HMAC verification — adapt to SBIEpay spec
        using var sha = new System.Security.Cryptography.HMACSHA256(Encoding.UTF8.GetBytes(_merchantKey));
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(data));
        var computed = Convert.ToHexString(hash).ToLowerInvariant();
        return string.Equals(computed, signature, StringComparison.OrdinalIgnoreCase);
    }
}