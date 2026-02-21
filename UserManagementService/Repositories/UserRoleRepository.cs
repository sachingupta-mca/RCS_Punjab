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
                SELECT id, country, state, division, district, block, circle 
                FROM users WHERE id = @actorUserId",
                new { actorUserId });

            if (actor == null) return Enumerable.Empty<User>();

            var normalizedScope = scopeLevel.Trim().ToLowerInvariant();

            // For each scope level, find users who share any of the actor's comma-separated values
            // e.g. actor.Division = "1,3"  →  find users WHERE division && ARRAY['1','3']
            string? actorValue = normalizedScope switch
            {
                "country"  => actor.Country,
                "state"    => actor.State,
                "division" => actor.Division,
                "district" => actor.District,
                "block"    => actor.Block,
                "circle"   => actor.Circle,
                _          => null
            };

            if (string.IsNullOrWhiteSpace(actorValue))
                return Enumerable.Empty<User>();

            // Split actor's comma-separated codes, match users who share at least one
            var codes = actorValue.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var sql = $@"
                SELECT users.*, 
                    (SELECT string_agg(r.role_name, ',') 
                     FROM user_roles ur 
                     JOIN roles r ON ur.role_id = r.id 
                     WHERE ur.user_id = users.id) AS RolesString
                FROM users WHERE is_active = true
                AND NOT EXISTS (
                    SELECT 1 FROM user_roles ur2 
                    JOIN roles r2 ON ur2.role_id = r2.id 
                    WHERE ur2.user_id = users.id AND r2.role_name = 'Applicant'
                )
                AND EXISTS (
                    SELECT 1 FROM unnest(string_to_array({normalizedScope}, ',')) AS c
                    WHERE c = ANY(@Codes)
                )";
            return await _db.QueryAsync<User>(sql, new { Codes = codes });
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
                SELECT id, country, state, division, district, block, circle
                FROM users WHERE id = @actorUserId",
                new { actorUserId });

            if (actor == null) return (Enumerable.Empty<User>(), 0);

            var normalizedScope = scopeLevel.Trim().ToLowerInvariant();

            string? actorValue = normalizedScope switch
            {
                "country"  => actor.Country,
                "state"    => actor.State,
                "division" => actor.Division,
                "district" => actor.District,
                "block"    => actor.Block,
                "circle"   => actor.Circle,
                _          => null
            };

            if (string.IsNullOrWhiteSpace(actorValue))
                return (Enumerable.Empty<User>(), 0);

            var codes = actorValue.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var normalizedSearch = string.IsNullOrWhiteSpace(search)
                ? null
                : $"%{search.Trim().ToLowerInvariant()}%";

            var whereClauses = new List<string>
            {
                $"EXISTS (SELECT 1 FROM unnest(string_to_array({normalizedScope}, ',')) AS c WHERE c = ANY(@Codes))"
            };
            var parameters = new DynamicParameters();
            parameters.Add("Codes", codes);

            // Exclude Applicant role
            whereClauses.Add(@"NOT EXISTS (
                SELECT 1 FROM user_roles ur2 
                JOIN roles r2 ON ur2.role_id = r2.id 
                WHERE ur2.user_id = users.id AND r2.role_name = 'Applicant'
            )");

            if (isActive.HasValue)
            {
                whereClauses.Add("is_active = @IsActive");
                parameters.Add("IsActive", isActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(normalizedSearch))
            {
                whereClauses.Add("(LOWER(name) LIKE @Search OR LOWER(email) LIKE @Search OR LOWER(mobile) LIKE @Search OR LOWER(district) LIKE @Search)");
                parameters.Add("Search", normalizedSearch);
            }

            var whereSql = $"WHERE {string.Join(" AND ", whereClauses)}";
            var countSql = $"SELECT COUNT(*) FROM users {whereSql}";
            var itemsSql = $@"
                SELECT users.*, 
                    (SELECT string_agg(r.role_name, ',') 
                     FROM user_roles ur 
                     JOIN roles r ON ur.role_id = r.id 
                     WHERE ur.user_id = users.id) AS RolesString
                FROM users {whereSql} 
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
