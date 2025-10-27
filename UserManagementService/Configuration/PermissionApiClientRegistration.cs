using Authorization.Common.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;
using System.Net.Http;
using UserManagementService.APIClients;

namespace UserManagementService.Configuration
{
    public static class PermissionApiClientRegistration
    {
        public static IServiceCollection AddPermissionClient(this IServiceCollection services, IConfiguration configuration)
        {
            var userServiceBaseUrl = configuration["Services:UserServiceBaseUrl"];
            if (string.IsNullOrEmpty(userServiceBaseUrl))
            {
                throw new ArgumentException("Missing Services:UserServiceBaseUrl configuration.");
            }

            services.AddHttpContextAccessor();

            services.AddHttpClient<IPermissionApiClient, PermissionApiClient>(client =>
            {
                client.BaseAddress = new Uri(userServiceBaseUrl);
            })
            .SetHandlerLifetime(TimeSpan.FromMinutes(5))
            .AddPolicyHandler(GetRetryPolicy());

            return services;
        }
        private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .WaitAndRetryAsync(3, retryAttempt =>
                    TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))); // exponential backoff
        }
    }
}
