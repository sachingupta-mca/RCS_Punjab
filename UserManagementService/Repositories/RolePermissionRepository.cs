using Dapper;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;

namespace UserManagementService.Repositories
{
    public class RolePermissionRepository : IRolePermissionRepository
    {
        private readonly IDbConnection _db;

        public RolePermissionRepository(IDbConnection db) => _db = db;

        public async Task<IEnumerable<Permission>> GetPermissionsByRoleId(int roleId)
        {
            var sql = @"SELECT p.id,p.description,p.permission_key FROM permissions p
                    INNER JOIN role_permissions rp ON rp.permission_id = p.id
                    WHERE rp.role_id = @RoleId";
            return await _db.QueryAsync<Permission>(sql, new { RoleId = roleId });
        }

        public async Task<IEnumerable<Permission>> GetPermissionsByUserId(Guid userId)
        {
            var sql = @"SELECT DISTINCT p.* FROM permissions p
                    INNER JOIN role_permissions rp ON rp.permission_id = p.id
                    INNER JOIN user_roles ur ON ur.role_id = rp.role_id
                    WHERE ur.user_id = @UserId";
            return await _db.QueryAsync<Permission>(sql, new { UserId = userId });
        }

        public async Task AssignPermissionAsync(int roleId, Guid permissionId)
        {
            await _db.ExecuteAsync("INSERT INTO role_permissions (role_id, permission_id) VALUES (@RoleId, @PermissionId)", new { roleId, permissionId });
        }

        public async Task AssignPermissionsAsync(int roleId, IEnumerable<Guid> permissionIds)
        {
            var ids = permissionIds?.Distinct().ToList();
            if (ids == null || ids.Count == 0)
            {
                return;
            }

            const string sql = "INSERT INTO role_permissions (role_id, permission_id) VALUES (@RoleId, @PermissionId)";
            var parameters = ids.Select(permissionId => new { RoleId = roleId, PermissionId = permissionId });
            await _db.ExecuteAsync(sql, parameters);
        }

        public async Task RemovePermissionAsync(int roleId, Guid permissionId)
        {
            await _db.ExecuteAsync("DELETE FROM role_permissions WHERE role_id = @RoleId AND permission_id = @PermissionId", new { roleId, permissionId });
        }

        public async Task RemovePermissionsAsync(int roleId, IEnumerable<Guid> permissionIds)
        {
            var ids = permissionIds?.Distinct().ToArray();
            if (ids == null || ids.Length == 0)
            {
                return;
            }

            const string sql = @"
                DELETE FROM role_permissions
                WHERE role_id = @RoleId
                AND permission_id = ANY(@PermissionIds)"; // array match

            await _db.ExecuteAsync(sql, new { RoleId = roleId, PermissionIds = ids });
        }
    }


}
