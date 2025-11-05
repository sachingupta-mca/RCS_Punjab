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
            INSERT INTO roles (role_name, category, hierarchy_level, scope_level, description)
            VALUES (@RoleName, @Category, @HierarchyLevel, @ScopeLevel, @Description)
            ON CONFLICT (role_name) DO NOTHING";  // Prevent duplicates

        var roles = new[]
        {
            new Role { RoleName = "ApplicationAdministrator",Category="Admin",      HierarchyLevel = 1,  ScopeLevel = "System",   Description = "User Category: SuperAdmin. Business configuration and technical health configuration." },
            new Role { RoleName = "SystemAdministratorNIC",Category="Admin",      HierarchyLevel = 2,  ScopeLevel = "System",       Description = "User Category: Admin. Technical health; no business data." },
            new Role { RoleName = "NodalOfficerRCS",Category="Admin",             HierarchyLevel = 3,  ScopeLevel = "State-wide",   Description = "User Category: Admin. Business configuration." },
            new Role { RoleName = "RegistrarRCS",Category="Internal",                 HierarchyLevel = 4,  ScopeLevel = "State-wide",   Description = "User Category: Internal RCS Staff Roles. Overall administration across the state." },
            new Role { RoleName = "ChiefAuditor",Category="Internal",                   HierarchyLevel = 5,  ScopeLevel = "State-wide",   Description = "User Category: Internal RCS Staff Roles. Heads state-wide audit." },
            new Role { RoleName = "JointRegistrar",Category="Internal",            HierarchyLevel = 6,  ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Jurisdiction-level administration." },
            new Role { RoleName = "DeputyRegistrar",Category="Internal",           HierarchyLevel = 7,  ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Jurisdiction-level administration." },
            new Role { RoleName = "AssistantRegistrar",Category="Internal",        HierarchyLevel = 8,  ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Jurisdiction-level operations." },
            new Role { RoleName = "SrAuditor",Category="Internal",                     HierarchyLevel = 9,  ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Senior audit responsibilities." },
            new Role { RoleName = "AuditInspector",Category="Internal",                 HierarchyLevel = 10, ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Audit inspections." },
            new Role { RoleName = "Inspector",Category="Internal",                       HierarchyLevel = 11, ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Field inspections." },
            new Role { RoleName = "AccountOfficer",Category="Internal",                 HierarchyLevel = 12, ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Accounts and finance." },
            new Role { RoleName = "DealingHandClerk",Category="Internal",            HierarchyLevel = 13, ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Case processing and clerical work." },
            new Role { RoleName = "ReturningOfficer",Category="Functional",          HierarchyLevel = 14, ScopeLevel = "Case-specific", Description = "User Category: Internal (Functional). Manages a single election." },
            new Role { RoleName = "Liquidator",Category="Functional",                      HierarchyLevel = 15, ScopeLevel = "Case-specific", Description = "User Category: Internal (Functional). Manages a single liquidation." },
            new Role { RoleName = "Society User (Admin)",Category="Society",            HierarchyLevel = 16, ScopeLevel = "Society",      Description = "User Category: Society. Official representative; scope limited to own society." },
            new Role { RoleName = "Applicant (Authenticated)",Category="Public",       HierarchyLevel = 17, ScopeLevel = "City",         Description = "User Category: Public. Apply to register a new society." },
        };

        foreach (var role in roles)
        {
            await _db.ExecuteAsync(sql, new
            {
                role.RoleName,
                role.Category,
                role.HierarchyLevel,
                role.ScopeLevel,
                role.Description
            });
        }
    }
}
