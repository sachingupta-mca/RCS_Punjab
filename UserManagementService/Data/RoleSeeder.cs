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
            INSERT INTO roles (role_name, role_key, category, hierarchy_level, scope_level, description)
            VALUES (@RoleName, @RoleKey, @Category, @HierarchyLevel, @ScopeLevel, @Description)
            ON CONFLICT (role_name) DO NOTHING";  // Prevent duplicates

        var roles = new[]
        {
            new Role { RoleName = "Application Administrator", RoleKey = "ApplicationAdministrator", Category="Admin",      HierarchyLevel = 1,  ScopeLevel = "System",   Description = "User Category: SuperAdmin. Business configuration and technical health configuration." },
            new Role { RoleName = "System Administrator NIC", RoleKey = "SystemAdministratorNIC", Category="Admin",      HierarchyLevel = 2,  ScopeLevel = "System",       Description = "User Category: Admin. Technical health; no business data." },
            new Role { RoleName = "Nodal Officer RCS", RoleKey = "NodalOfficerRCS", Category="Admin",             HierarchyLevel = 3,  ScopeLevel = "State-wide",   Description = "User Category: Admin. Business configuration." },
            new Role { RoleName = "Registrar RCS", RoleKey = "RegistrarRCS", Category="Internal",                 HierarchyLevel = 4,  ScopeLevel = "State-wide",   Description = "User Category: Internal RCS Staff Roles. Overall administration across the state." },
            new Role { RoleName = "Chief Auditor", RoleKey = "ChiefAuditor", Category="Internal",                   HierarchyLevel = 5,  ScopeLevel = "State-wide",   Description = "User Category: Internal RCS Staff Roles. Heads state-wide audit." },
            new Role { RoleName = "Joint Registrar", RoleKey = "JointRegistrar", Category="Internal",            HierarchyLevel = 6,  ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Jurisdiction-level administration." },
            new Role { RoleName = "Deputy Registrar", RoleKey = "DeputyRegistrar", Category="Internal",           HierarchyLevel = 7,  ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Jurisdiction-level administration." },
            new Role { RoleName = "Assistant Registrar", RoleKey = "AssistantRegistrar", Category="Internal",        HierarchyLevel = 8,  ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Jurisdiction-level operations." },
            new Role { RoleName = "Sr Auditor", RoleKey = "SrAuditor", Category="Internal",                     HierarchyLevel = 9,  ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Senior audit responsibilities." },
            new Role { RoleName = "Audit Inspector", RoleKey = "AuditInspector", Category="Internal",                 HierarchyLevel = 10, ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Audit inspections." },
            new Role { RoleName = "Inspector", RoleKey = "Inspector", Category="Internal",                       HierarchyLevel = 11, ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Field inspections." },
            new Role { RoleName = "Account Officer", RoleKey = "AccountOfficer", Category="Internal",                 HierarchyLevel = 12, ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Accounts and finance." },
            new Role { RoleName = "Dealing Hand Clerk", RoleKey = "DealingHandClerk",Category="Internal",            HierarchyLevel = 13, ScopeLevel = "Jurisdiction", Description = "User Category: Internal RCS Staff Roles. Case processing and clerical work." },
            new Role { RoleName = "Returning Officer", RoleKey = "ReturningOfficer",Category="Functional",          HierarchyLevel = 14, ScopeLevel = "Case-specific", Description = "User Category: Internal (Functional). Manages a single election." },
            new Role { RoleName = "Liquidator", RoleKey = "Liquidator",Category="Functional",                      HierarchyLevel = 15, ScopeLevel = "Case-specific", Description = "User Category: Internal (Functional). Manages a single liquidation." },
            new Role { RoleName = "Society User", RoleKey = "SocietyUser",Category="Society",            HierarchyLevel = 16, ScopeLevel = "Society",      Description = "User Category: Society. Official representative; scope limited to own society." },
            new Role { RoleName = "Applicant", RoleKey = "Applicant",Category="Public",       HierarchyLevel = 17, ScopeLevel = "City",         Description = "User Category: Public. Apply to register a new society." },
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
