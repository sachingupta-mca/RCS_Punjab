using Authorization.Common.Authorization;
using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

public class AdminPermissionSeeder
{
    private readonly IDbConnection _db;

    public AdminPermissionSeeder(IDbConnection db)
    {
        _db = db;
    }

    public async Task SeedAsync()
    {
        var adminRoleId = await _db.ExecuteScalarAsync<int?>(
            "SELECT id FROM roles WHERE LOWER(role_key) = 'admin' LIMIT 1");

        if (!adminRoleId.HasValue)
        {
            return;
        }

        var allPermissionIds = await _db.QueryAsync<Guid>("SELECT id FROM permissions");
        if (allPermissionIds == null)
        {
            return;
        }

        var dashboardPermissionKeys = new[]
        {
            AppPermissions.WorkspaceAdminDashboard,
            AppPermissions.WorkspaceNodalOfficerUserDashboard,
            AppPermissions.WorkspaceRegistrarUserDashboard,
            AppPermissions.WorkspaceChiefauditorUserDashboard,
            AppPermissions.WorkspaceJointregistrarUserDashboard,
            AppPermissions.WorkspaceDeputyregistrarUserDashboard,
            AppPermissions.WorkspaceAssistantRegistrarUserDashboard,
            AppPermissions.WorkspaceSRAuditorUserDashboard,
            AppPermissions.WorkspaceAuditInspectorUserDashboard,
            AppPermissions.WorkspaceInspectorUserDashboard,
            AppPermissions.WorkspaceAccountofficerUserDashboard,
            AppPermissions.WorkspaceDealingHandUserDashboard,
            AppPermissions.WorkspaceReturningOfficerUserDashboard,
            AppPermissions.WorkspaceLiquidatorUserDashboard,
            AppPermissions.WorkspaceSocietyDashboard,
            AppPermissions.WorkspaceApplicantDashboard

        };

        var dashboardPermissionIds = new HashSet<Guid>(await _db.QueryAsync<Guid>(
            @"SELECT id FROM permissions WHERE permission_key = ANY(@PermissionKeys)",
            new { PermissionKeys = dashboardPermissionKeys }));

        foreach (var permissionId in allPermissionIds)
        {
            if (dashboardPermissionIds.Contains(permissionId))
            {
                continue;
            }

            bool alreadyExists = await _db.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (
                    SELECT 1 FROM role_permissions
                    WHERE role_id = @RoleId AND permission_id = @PermissionId
                )",
                new { RoleId = adminRoleId.Value, PermissionId = permissionId });

            if (!alreadyExists)
            {
                await _db.ExecuteAsync(
                    @"INSERT INTO role_permissions (role_id, permission_id)
                      VALUES (@RoleId, @PermissionId)",
                    new { RoleId = adminRoleId.Value, PermissionId = permissionId });
            }
        }
    }
}
