using Dapper;
using System.Data;
using System.Linq;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;

namespace UserManagementService.Repositories
{
    public class UserRoleRepository : IUserRoleRepository
    {
        private readonly IDbConnection _db;
        public UserRoleRepository(IDbConnection db) => _db = db;

        public async Task AssignRoleAsync(Guid userId, int roleId)
        {
            var UserKey = await _db.QueryFirstOrDefaultAsync<string>("SELECT role_key FROM roles WHERE id = @RoleId", new { RoleId = roleId });
            if (string.IsNullOrWhiteSpace(UserKey))
            {
                throw new ArgumentException("Invalid roleId provided.", nameof(roleId));
            }
            const string sql = "UPDATE users SET user_type = @UserKey WHERE id = @Id";
            var affectedRows = await _db.ExecuteAsync(sql, new { Id = userId, UserKey });

            if (affectedRows == 0)
            {
                throw new InvalidOperationException("user_key update failed because the user was not found.");
            }
            await _db.ExecuteAsync("INSERT INTO user_roles (user_id, role_id) VALUES (@UserId, @RoleId)", new { userId, roleId });
            
        }

        public async Task RemoveRoleAsync(Guid userId, int roleId)
        {
            var UserKey = "applicant"; // Default role key
            if (string.IsNullOrWhiteSpace(UserKey))
            {
                throw new ArgumentException("Invalid roleId provided.", nameof(roleId));
            }
            const string sql = "UPDATE users SET user_type = @UserKey WHERE id = @Id";
            var affectedRows = await _db.ExecuteAsync(sql, new { Id = userId, UserKey });

            if (affectedRows == 0)
            {
                throw new InvalidOperationException("user_key update failed because the user was not found.");
            }
            await _db.ExecuteAsync("DELETE FROM user_roles WHERE user_id = @UserId AND role_id = @RoleId", new { userId, roleId });
        }

        public async Task<IEnumerable<Role>> GetRolesByUserId(Guid userId)
        {
            var sql = @"SELECT r.* FROM roles r
                    INNER JOIN user_roles ur ON ur.role_id = r.id
                    WHERE ur.user_id = @UserId";
            return await _db.QueryAsync<Role>(sql, new { UserId = userId });
        }

        public async Task<(int HierarchyLevel, string ScopeLevel)> GetUserHighestRoleInfo(Guid userId)
        {
            var sql = @"
            SELECT r.hierarchy_level, r.scope_level
            FROM roles r
            JOIN user_roles ur ON ur.role_id = r.id
            WHERE ur.user_id = @userId
            ORDER BY r.hierarchy_level ASC
            LIMIT 1";

            var result = await _db.QueryFirstOrDefaultAsync<(int, string)>(sql, new { userId });
            return result;
        }

        public async Task<IEnumerable<User>> GetUsersUnderScope(Guid actorUserId, string scopeLevel)
        {
            if (string.IsNullOrWhiteSpace(scopeLevel))
                throw new ArgumentException("Scope level is required", nameof(scopeLevel));

            var actor = await _db.QueryFirstOrDefaultAsync<User>(@"
                SELECT country, state, district, tehsil, circle FROM users WHERE id = @actorUserId",
                new { actorUserId });

            if (actor == null)
                return Enumerable.Empty<User>();

            var normalizedScope = scopeLevel.Trim().ToLowerInvariant();

            var (column, value) = normalizedScope switch
            {
                "country" => ("country", actor.Country),
                "state" => ("state", actor.State),
                "district" => ("district", actor.District),
                "tehsil" => ("tehsil", actor.Tehsil),
                "circle" => ("circle", actor.Circle),
                _ => throw new ArgumentException("Invalid scope level", nameof(scopeLevel))
            };

            if (string.IsNullOrWhiteSpace(value))
                return Enumerable.Empty<User>();

            var sql = $"SELECT * FROM users WHERE is_active = true AND {column} = @value";
            return await _db.QueryAsync<User>(sql, new { value });
        }
    }

}
