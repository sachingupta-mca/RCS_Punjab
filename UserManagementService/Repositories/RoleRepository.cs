using Dapper;
using System.Data;
using System.Reflection;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;

namespace UserManagementService.Repositories
{
    public class RoleRepository : IRoleRepository
    {
        private readonly IDbConnection _db;
        public RoleRepository(IDbConnection db) => _db = db;

        // public async Task<IEnumerable<Role>> GetAllAsync() => await _db.QueryAsync<Role>("SELECT * FROM roles");
        public async Task<IEnumerable<Role>> GetAllAsync() => await _db.QueryAsync<Role>("SELECT id, role_name AS RoleName, role_key AS RoleKey, category AS Category, hierarchy_level AS HierarchyLevel, scope_level AS ScopeLevel, description FROM roles");
        public async Task<Role?> GetByIdAsync(int id) => await _db.QueryFirstOrDefaultAsync<Role>("SELECT id, role_name AS RoleName, role_key AS RoleKey, category AS Category, hierarchy_level AS HierarchyLevel, scope_level AS ScopeLevel, description FROM roles WHERE id = @id", new { id });
        public async Task<Role?> CheckBeforeCreateAsync(string roleName) => await _db.QueryFirstOrDefaultAsync<Role>("SELECT * FROM roles WHERE role_name = @RoleName", new { RoleName = roleName });
        public async Task<Role?> GetByKeyAsync(string roleKey) => await _db.QueryFirstOrDefaultAsync<Role>("SELECT * FROM roles WHERE role_key = @RoleKey", new { RoleKey = roleKey });
        public async Task CreateAsync(Role role) => await _db.ExecuteAsync("INSERT INTO roles (role_name, role_key, category, hierarchy_level, scope_level, description) VALUES (@RoleName, @RoleKey, @Category, @HierarchyLevel, @ScopeLevel, @Description)", role);
        public async Task UpdateAsync(Role role) => await _db.ExecuteAsync("UPDATE roles SET role_name = @RoleName, role_key = @RoleKey, category = @Category, hierarchy_level = @HierarchyLevel, scope_level = @ScopeLevel, description = @Description WHERE id = @Id", role);   
        public async Task DeleteAsync(int id) => await _db.ExecuteAsync("DELETE FROM roles WHERE id = @id", new { id });

        public async Task<bool> UserHasPermission(Guid userId, string permissionKey)
        {
            var sql = @"SELECT COUNT(1) FROM user_roles ur
                     JOIN role_permissions rp ON ur.role_id = rp.role_id
                     JOIN permissions p ON rp.permission_id = p.id
                     WHERE ur.user_id = @userId AND p.permission_key = @permissionKey";
            var count = await _db.ExecuteScalarAsync<int>(sql, new { userId, permissionKey });
            return count > 0;
        }
    }
}
