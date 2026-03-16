using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.Exceptions;

namespace RcsPunjabCoperateSociety.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ApiException apiException)
        {
            _logger.LogWarning(apiException, "Handled API exception for request {Path}", context.Request.Path);
            context.Response.StatusCode = apiException.StatusCode;
            context.Response.ContentType = "application/json";

            var payload = new
            {
                TraceId = context.TraceIdentifier,
                Message = apiException.Message,
                Details = apiException.Details
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while processing request {Path}", context.Request.Path);
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";

            var payload = new
            {
                TraceId = context.TraceIdentifier,
                Message = "An unexpected error occurred. Please try again later."
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
        }
    }
}
