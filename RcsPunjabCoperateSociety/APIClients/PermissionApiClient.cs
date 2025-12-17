using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System;

namespace RcsPunjabCoperateSociety.APIClients
{
    public class PermissionApiClient : IPermissionApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<PermissionApiClient> _logger;

        public PermissionApiClient(HttpClient httpClient, IHttpContextAccessor httpContextAccessor, ILogger<PermissionApiClient> logger)
        {
            _httpClient = httpClient;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        public async Task<bool> HasPermissionAsync(Guid userId, string permissionKey)
        {
            var token = _httpContextAccessor.HttpContext?.Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrWhiteSpace(token))
            {
                var bearerToken = token.Replace("Bearer ", string.Empty, StringComparison.OrdinalIgnoreCase);
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
            }
            else
            {
                _httpClient.DefaultRequestHeaders.Authorization = null;
            }

            try
            {
                var response = await _httpClient.GetFromJsonAsync<PermissionCheckResponse>(
                    $"/api/role-permissions/users/{userId}/permissions/{permissionKey}/check");
                return response?.HasPermission ?? false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to fetch permissions for user {UserId}", userId);
                return false;
            }
        }

        private sealed record PermissionCheckResponse(bool HasPermission);
    }
}
