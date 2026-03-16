namespace NotificationService.Infrastructure.HTTP;

public class ResilientHttpClient : IResilientHttpClient
{
    private readonly IHttpClientFactory _httpClientFactory;

    public ResilientHttpClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public Task<HttpResponseMessage> SendAsync(string clientName, HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(clientName);
        return client.SendAsync(request, cancellationToken);
    }
}
