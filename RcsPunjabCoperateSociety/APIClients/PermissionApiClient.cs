using Authorization.Common.Authorization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using UserManagementService.Services.Interface;

namespace RcsPunjabCoperateSociety.APIClients
{
    public class PermissionApiClient : IPermissionApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IRoleService _roleService;

        public PermissionApiClient(HttpClient httpClient, IHttpContextAccessor httpContextAccessor, IRoleService roleService)
        {
            _httpClient = httpClient;
            _httpContextAccessor = httpContextAccessor;
            _roleService = roleService;
        }

        public async Task<bool> HasPermissionAsync(Guid userId, string permissionKey)
        {
            var hasPermission = await _roleService.UserHasPermission(userId, permissionKey);

            return hasPermission;
        }
    }
}



