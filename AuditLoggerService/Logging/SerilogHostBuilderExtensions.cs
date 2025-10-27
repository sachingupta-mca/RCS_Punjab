using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace AuditLoggerService.Logging;

public static class SerilogHostBuilderExtensions
{
    public static IHostBuilder UseSharedSerilog(this IHostBuilder builder)
    {
        return builder.UseSerilog((context, services, loggerConfiguration) =>
        {
            var serilogSection = context.Configuration.GetSection("Serilog");

            loggerConfiguration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Environment", context.HostingEnvironment.EnvironmentName);

            if (!serilogSection.Exists())
            {
                loggerConfiguration.MinimumLevel.Information();
                loggerConfiguration.WriteTo.Console();
            }
        });
    }
}
