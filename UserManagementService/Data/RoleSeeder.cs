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
        // Skip seeding if roles already populated
        var count = await _db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM roles");
        if (count > 0) return;

        const string sql = @"
            INSERT INTO roles (role_name, role_key, category, hierarchy_level, scope_level, description)
            VALUES (@RoleName, @RoleKey, @Category, @HierarchyLevel, @ScopeLevel, @Description)
            ON CONFLICT (role_key) DO NOTHING";

        var roles = new[]
        {
            new Role { RoleName = "Admin", RoleKey = "admin", Category="Super Admin",      HierarchyLevel = 1,  ScopeLevel = "country",   Description = "User Category: SuperAdmin. Business configuration and technical health configuration." },
            new Role { RoleName = "System Administrator NIC", RoleKey = "systemadministratornic", Category="Admin",      HierarchyLevel = 2,  ScopeLevel = "country",       Description = "User Category: Admin. Technical health; no business data." },
            new Role { RoleName = "Nodalofficer", RoleKey = "nodalofficer", Category="Admin",             HierarchyLevel = 3,  ScopeLevel = "state",   Description = "User Category: Admin. Business configuration." },
            new Role { RoleName = "Registrar", RoleKey = "registrar", Category="Internal",                 HierarchyLevel = 4,  ScopeLevel = "district",   Description = "User Category: Internal RCS Staff Roles. Overall administration across the state." },
            new Role { RoleName = "Chief Auditor", RoleKey = "chiefauditor", Category="Internal",                   HierarchyLevel = 5,  ScopeLevel = "district",   Description = "User Category: Internal RCS Staff Roles. Heads state-wide audit." },
            new Role { RoleName = "Joint Registrar", RoleKey = "jointregistrar", Category="Internal",            HierarchyLevel = 6,  ScopeLevel = "division", Description = "User Category: Internal RCS Staff Roles. Jurisdiction-level administration." },
            new Role { RoleName = "Deputy Registrar", RoleKey = "deputyregistrar", Category="Internal",           HierarchyLevel = 7,  ScopeLevel = "district", Description = "User Category: Internal RCS Staff Roles. Jurisdiction-level administration." },
            new Role { RoleName = "Assistant Registrar", RoleKey = "assistantregistrar", Category="Internal",        HierarchyLevel = 8,  ScopeLevel = "block", Description = "User Category: Internal RCS Staff Roles. Jurisdiction-level operations." },
            new Role { RoleName = "Audit Officer ", RoleKey = "auditOfficer",Category="Internal",   HierarchyLevel = 9, ScopeLevel = "district",         Description = "User Category: Internal. Audit Officer." },
            new Role { RoleName = "SR Auditor", RoleKey = "srauditor", Category="Internal",                     HierarchyLevel = 10,  ScopeLevel = "district", Description = "User Category: Internal RCS Staff Roles. Senior audit responsibilities." },
            new Role { RoleName = "Audit Inspector", RoleKey = "auditinspector", Category="Internal",                 HierarchyLevel = 11, ScopeLevel = "district", Description = "User Category: Internal RCS Staff Roles. Audit inspections." },
            new Role { RoleName = "Inspector", RoleKey = "inspector", Category="Internal",                       HierarchyLevel = 12, ScopeLevel = "circle", Description = "User Category: Internal RCS Staff Roles. Field inspections." },
            new Role { RoleName = "Account Officer", RoleKey = "accountofficer", Category="Internal",                 HierarchyLevel = 13, ScopeLevel = "district", Description = "User Category: Internal RCS Staff Roles. Accounts and finance." },
            new Role { RoleName = "Dealing Hand", RoleKey = "dealinghand",Category="Internal",            HierarchyLevel = 14, ScopeLevel = "district", Description = "User Category: Internal RCS Staff Roles. Case processing and clerical work." },
            new Role { RoleName = "Returning Officer", RoleKey = "returningofficer",Category="Functional",          HierarchyLevel = 15, ScopeLevel = "district", Description = "User Category: Internal (Functional). Manages a single election." },
            new Role { RoleName = "Liquidator", RoleKey = "liquidator",Category="Functional",                      HierarchyLevel = 16, ScopeLevel = "district", Description = "User Category: Internal (Functional). Manages a single liquidation." },
            new Role { RoleName = "Society User", RoleKey = "societyuser",Category="Society",            HierarchyLevel = 17, ScopeLevel = "block",      Description = "User Category: Society. Official representative; scope limited to own society." },
            new Role { RoleName = "Applicant", RoleKey = "applicant",Category="Public",       HierarchyLevel = 18, ScopeLevel = "block",         Description = "User Category: Public. Apply to register a new society." },
        };

        foreach (var role in roles)
        {
            await _db.ExecuteAsync(sql, new
            {
                role.RoleName,
                role.RoleKey,
                role.Category,
                role.HierarchyLevel,
                role.ScopeLevel,
                role.Description
            });
        }
    }
}
