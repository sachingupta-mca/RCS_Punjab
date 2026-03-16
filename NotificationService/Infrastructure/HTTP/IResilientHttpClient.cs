namespace NotificationService.Infrastructure.HTTP;

public interface IResilientHttpClient
{
    Task<HttpResponseMessage> SendAsync(string clientName, HttpRequestMessage request, CancellationToken cancellationToken);
}
