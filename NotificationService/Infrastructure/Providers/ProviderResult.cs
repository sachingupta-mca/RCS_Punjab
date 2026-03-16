namespace NotificationService.Infrastructure.Providers;

public class ProviderResult
{
    public bool Success { get; init; }
    public int? StatusCode { get; init; }
    public string? Error { get; init; }
    public string? ExternalReference { get; init; }
    public string RawRequest { get; init; } = string.Empty;
    public string RawResponse { get; init; } = string.Empty;

    public static ProviderResult Ok(int? statusCode, string rawRequest, string rawResponse, string? reference = null)
        => new()
        {
            Success = true,
            StatusCode = statusCode,
            RawRequest = rawRequest,
            RawResponse = rawResponse,
            ExternalReference = reference
        };

    public static ProviderResult Fail(int? statusCode, string rawRequest, string rawResponse, string error)
        => new()
        {
            Success = false,
            StatusCode = statusCode,
            RawRequest = rawRequest,
            RawResponse = rawResponse,
            Error = error
        };

    public static ProviderResult Fail(string rawRequest, string error)
        => Fail(null, rawRequest, string.Empty, error);
}
