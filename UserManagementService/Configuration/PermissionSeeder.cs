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

            await AssignDefaultRolePermissions(services);
        }

        private static async Task AssignDefaultRolePermissions(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var rolePermissionService = scope.ServiceProvider.GetRequiredService<IRolePermissionService>();

            // We need to resolve Role IDs and Permission IDs.
            // Re-using the logic from the deleted seeder but inside this static method.

            var db = scope.ServiceProvider.GetRequiredService<System.Data.IDbConnection>();

            // 1. Get Role IDs
            var societyUserRoleId = await Dapper.SqlMapper.ExecuteScalarAsync<int?>(db, "SELECT id FROM roles WHERE role_key = 'societyuser'");
            var assistantRegistrarRoleId = await Dapper.SqlMapper.ExecuteScalarAsync<int?>(db, "SELECT id FROM roles WHERE role_key = 'assistantregistrar'");
            var dealingHandRoleId = await Dapper.SqlMapper.ExecuteScalarAsync<int?>(db, "SELECT id FROM roles WHERE role_key = 'dealinghand'");

            if (!societyUserRoleId.HasValue && !assistantRegistrarRoleId.HasValue && !dealingHandRoleId.HasValue) return;

            // 2. Define Mappings
            var mappings = new Dictionary<string, string[]>
            {
                ["societyuser"] = new[]
                {
                    AppPermissions.AmendmentSocietySave,
                    AppPermissions.AmendmentSocietyView,
                    // Annual Return
                    AppPermissions.AnnualReturnSubmit,
                    AppPermissions.AnnualReturnResubmit,
                    AppPermissions.AnnualReturnView
                },
                ["assistantregistrar"] = new[]
                {
                    AppPermissions.AmendmentArView,
                    AppPermissions.AmendmentArApprove,
                    AppPermissions.AmendmentArReject,
                    AppPermissions.AmendmentArReturn,
                    
                    // Registration Workflow
                    AppPermissions.WorkflowActionsPendingArReview,
                    AppPermissions.WorkflowActionsPendingArApproval,
                    AppPermissions.ApprovalsInboxViewArReview,
                    AppPermissions.ApprovalsInboxViewPendingApproval,

                    // Annual Return
                    AppPermissions.AnnualReturnApprove,
                    AppPermissions.AnnualReturnReturnToDh,
                    AppPermissions.AnnualReturnView
                },
                ["dealinghand"] = new[]
                {
                    // Annual Return
                    AppPermissions.AnnualReturnForwardAr,
                    AppPermissions.AnnualReturnReturnToSociety,
                    AppPermissions.AnnualReturnView
                }
            };

            // 3. Assign
            foreach (var (roleKey, permissions) in mappings)
            {
                int? roleId = null;
                if (roleKey == "societyuser") roleId = societyUserRoleId;
                else if (roleKey == "assistantregistrar") roleId = assistantRegistrarRoleId;
                else if (roleKey == "dealinghand") roleId = dealingHandRoleId;

                if (!roleId.HasValue) continue;

                foreach (var permKey in permissions)
                {
                    var permissionId = await Dapper.SqlMapper.ExecuteScalarAsync<Guid?>(db, "SELECT id FROM permissions WHERE permission_key = @Key", new { Key = permKey });
                    if (permissionId.HasValue)
                    {
                        var exists = await Dapper.SqlMapper.ExecuteScalarAsync<bool>(db,
                           "SELECT EXISTS(SELECT 1 FROM role_permissions WHERE role_id = @RoleId AND permission_id = @PermissionId)",
                           new { RoleId = roleId.Value, PermissionId = permissionId.Value });

                        if (!exists)
                        {
                            await rolePermissionService.AssignPermissionAsync(roleId.Value, permissionId.Value);
                        }
                    }
                }
            }
        }
    }
}
