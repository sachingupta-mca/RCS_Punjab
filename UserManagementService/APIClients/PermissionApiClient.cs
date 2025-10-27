using Authorization.Common.Authorization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using UserManagementService.Services.Interface;

namespace UserManagementService.APIClients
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

        //public async Task<bool> HasPermissionAsync(Guid userId, string permissionKey)
        //{
        //    var token = _httpContextAccessor.HttpContext?.Request.Headers["Authorization"].ToString();
        //    if (!string.IsNullOrEmpty(token))
        //    {
        //        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Replace("Bearer ", ""));
        //    }

        //    try
        //    {
        //        var permissions = await _httpClient.GetFromJsonAsync<List<string>>($"/api/users/{userId}/permissions");
        //        return permissions?.Contains(permissionKey) ?? false;
        //    }
        //    catch (Exception ex)
        //    {
        //        // Optional: log or handle fallback
        //        return false;
        //    }
        //}
    }
}



