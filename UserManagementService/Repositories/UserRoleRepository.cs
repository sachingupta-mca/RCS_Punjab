using Dapper;
using System.Collections.Generic;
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
            await _db.ExecuteAsync("INSERT INTO user_roles (user_id, role_id) VALUES (@UserId, @RoleId)", new { userId, roleId });
            
        }

        public async Task RemoveRoleAsync(Guid userId, int roleId)
        {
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
                SELECT country, state, district, block FROM users WHERE id = @actorUserId",
                new { actorUserId });

            if (actor == null)
                return Enumerable.Empty<User>();

            var normalizedScope = scopeLevel.Trim().ToLowerInvariant();

            var (column, value) = normalizedScope switch
            {
                "country" => ("country", actor.Country),
                "state" => ("state", actor.State),
                "district" => ("district", actor.District),
                "block" => ("block", actor.Block),
                _ => (null, null) 
            };

            if (column == null || value == null)
            {
                // Log invalid scope level if possible, otherwise just return empty to fail safe
                return Enumerable.Empty<User>();
            }

            if (string.IsNullOrWhiteSpace(value))
                return Enumerable.Empty<User>();

            var sql = $"SELECT * FROM users WHERE is_active = true AND {column} = @value";
            return await _db.QueryAsync<User>(sql, new { value });
        }

        public async Task<(IEnumerable<User> Items, int TotalCount)> GetUsersUnderScopePaged(
            Guid actorUserId,
            string scopeLevel,
            int page,
            int pageSize,
            string? search,
            bool? isActive
        )
        {
            if (string.IsNullOrWhiteSpace(scopeLevel))
                throw new ArgumentException("Scope level is required", nameof(scopeLevel));
                    
            var actor = await _db.QueryFirstOrDefaultAsync<User>(@"
                SELECT
                    r.role_name,
                    u.id,
                    u.country,
                    u.state,
                    u.district,
                    u.block
                FROM users u
                INNER JOIN user_roles ur ON ur.user_id = u.id
                LEFT JOIN roles r ON r.id = ur.role_id
                WHERE u.id = @actorUserId;",
                new { actorUserId });
    
            if (actor == null)
                return (Enumerable.Empty<User>(), 0);

            var normalizedScope = scopeLevel.Trim().ToLowerInvariant();

            var (column, value) = normalizedScope switch
            {
                "country" => ("country", actor.Country),
                "state" => ("state", actor.State),
                "district" => ("district", actor.District),
                "block" => ("block", actor.Block),
                _ => (null, null) 
            };
            
            if (column == null || value == null)
            {
                return (Enumerable.Empty<User>(), 0);
            }

            if (string.IsNullOrWhiteSpace(value))
                return (Enumerable.Empty<User>(), 0);

            var normalizedSearch = string.IsNullOrWhiteSpace(search)
                ? null
                : $"%{search.Trim().ToLowerInvariant()}%";

            var whereClauses = new List<string> { $"{column} = @ScopeValue" };
            var parameters = new DynamicParameters();
            parameters.Add("ScopeValue", value);

            if (isActive.HasValue)
            {
                whereClauses.Add("is_active = @IsActive");
                parameters.Add("IsActive", isActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(normalizedSearch))
            {
                whereClauses.Add(
                    "(LOWER(name) LIKE @Search OR LOWER(email) LIKE @Search OR LOWER(mobile) LIKE @Search OR LOWER(district) LIKE @Search)"
                );
                parameters.Add("Search", normalizedSearch);
            }

            var whereSql = $"WHERE {string.Join(" AND ", whereClauses)}";
            var countSql = $"SELECT COUNT(*) FROM users {whereSql}";
            var itemsSql = $@"SELECT * FROM users
                {whereSql}
                ORDER BY name ASC
                LIMIT @PageSize OFFSET @Offset";

            var offset = (page - 1) * pageSize;
            parameters.Add("PageSize", pageSize);
            parameters.Add("Offset", offset);

            var total = await _db.ExecuteScalarAsync<int>(countSql, parameters);
            var items = await _db.QueryAsync<User>(itemsSql, parameters);

            return (items, total);
        }
    }

}
