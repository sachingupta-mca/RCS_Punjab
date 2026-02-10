using Authorization.Common.Authorization;
using System.Linq;
using System.Reflection;
using UserManagementService.DTOs;
using UserManagementService.Services.Interface;

namespace UserManagementService.Configuration
{
    public static class PermissionSeeder
    {
        public static async Task SyncPermissionsAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var permissionService = scope.ServiceProvider.GetRequiredService<IPermissionService>();

            var keys = typeof(AppPermissions)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => f.GetValue(null)?.ToString())
                .Where(k => !string.IsNullOrEmpty(k))
                .Distinct()
                .ToList();

            var existingPermissions = await permissionService.GetAllAsync(); // assumes this method returns List<string>

            foreach (var key in keys.Except(existingPermissions.Select(x => x.PermissionKey)))
            {
                await permissionService.CreateAsync(new PermissionDto
                {
                    PermissionKey = key!,
                    Description = key.Replace("_", " ")
                });
            }
        }
    }
}
