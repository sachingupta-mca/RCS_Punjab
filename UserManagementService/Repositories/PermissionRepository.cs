using Dapper;
using System.Data;
using System.Reflection;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;

namespace UserManagementService.Repositories
{
    public class PermissionRepository : IPermissionRepository
    {
        private readonly IDbConnection _db;
        public PermissionRepository(IDbConnection db) => _db = db;

        public async Task<IEnumerable<Permission>> GetAllAsync() => await _db.QueryAsync<Permission>("SELECT id,description as Description,permission_key as PermissionKey FROM permissions");
        public async Task<Permission?> GetByIdAsync(Guid id) => await _db.QueryFirstOrDefaultAsync<Permission>("SELECT * FROM permissions WHERE id = @id", new { id });
        public async Task<Permission?> GetByKeyAsync(string permissionKey)
            => await _db.QueryFirstOrDefaultAsync<Permission>("SELECT * FROM permissions WHERE permission_key = @permissionKey", new { permissionKey });
        public async Task CreateAsync(Permission permission)
        {
            const string sql = @"
                INSERT INTO permissions (id, permission_key, description)
                VALUES (@Id, @PermissionKey, @Description)
                ON CONFLICT (permission_key) DO UPDATE
                SET description = EXCLUDED.description";

            await _db.ExecuteAsync(sql, permission);
        }
        public async Task UpdateAsync(Permission permission) => await _db.ExecuteAsync("UPDATE permissions SET permission_key = @PermissionKey, description = @Description WHERE id = @Id", permission);
        public async Task DeleteAsync(Guid id) => await _db.ExecuteAsync("DELETE FROM permissions WHERE id = @id", new { id });
    }
}
