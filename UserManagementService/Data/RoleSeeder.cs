using Dapper;
using System;
using System.Data;
using System.Threading.Tasks;
using UserManagementService.Entities;

public class RoleSeeder
{
    private readonly IDbConnection _db;

    public RoleSeeder(IDbConnection db)
    {
        _db = db;
    }

    public async Task SeedAsync()
    {
        const string sql = @"
            INSERT INTO roles (role_name, hierarchy_level, scope_level, description)
            VALUES (@RoleName, @HierarchyLevel, @ScopeLevel, @Description)
            ON CONFLICT (role_name) DO NOTHING";  // Prevent duplicates

        var roles = new[]
        {
            new Role { RoleName = "Admin", HierarchyLevel = 1, ScopeLevel = "City", Description = "Administrator with full permissions" },
            new Role { RoleName = "Manager", HierarchyLevel = 2, ScopeLevel = "locality", Description = "Manages department-level resources" },
            new Role { RoleName = "User", HierarchyLevel = 3, ScopeLevel = "state", Description = "Regular user with limited access" },
            new Role { RoleName = "User2", HierarchyLevel = 3, ScopeLevel = "country", Description = "Regular user with limited access" }
        };

        foreach (var role in roles)
        {
            await _db.ExecuteAsync(sql, new
            {
                role.RoleName,
                role.HierarchyLevel,
                role.ScopeLevel,
                role.Description
            });
        }
    }
}
