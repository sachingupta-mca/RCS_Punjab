using Dapper;
using System;
using System.Data;
using System.Threading.Tasks;
using UserManagementService.Services.Interface;

public class AdminUserSeeder
{
    private static readonly string[] AdminRoleKeys =
    {
        "admin"
    };

    private const string AdminName = "System Administrator";
    private const string AdminEmail = "admin@rcs.punjab.gov.in";
    private const string AdminMobile = "9999999999";
    private const string AdminPassword = "Admin@123";

    private readonly IDbConnection _db;
    private readonly IPasswordService _passwordService;

    public AdminUserSeeder(IDbConnection db, IPasswordService passwordService)
    {
        _db = db;
        _passwordService = passwordService;
    }

    public async Task SeedAsync()
    {
        var adminUserId = await EnsureAdminUserAsync();
        var adminRoleId = await GetAdminRoleIdAsync();

        if (!adminRoleId.HasValue)
        {
            Console.WriteLine("Unable to find an admin role key. Skipping admin user role assignment.");
            return;
        }

        await EnsureUserRoleAssignmentAsync(adminUserId, adminRoleId.Value);
    }

    private async Task<Guid> EnsureAdminUserAsync()
    {
        var existingUserId = await _db.ExecuteScalarAsync<Guid?>(
            @"SELECT id FROM users 
              WHERE (email IS NOT NULL AND LOWER(email) = @Email) 
                 OR (mobile IS NOT NULL AND mobile = @Mobile)
              LIMIT 1",
            new { Email = AdminEmail.ToLowerInvariant(), Mobile = AdminMobile });

        if (existingUserId.HasValue)
        {
            return existingUserId.Value;
        }

        var userId = Guid.NewGuid();
        var hashedPassword = _passwordService.Hash(AdminPassword);

        const string insertUserSql = @"
            INSERT INTO users (id, name, password, email, mobile, aadhaar_number, user_type, country, state, district, tehsil, circle, is_active, created_at)
            VALUES (@Id, @Name, @Password, @Email, @Mobile, @AadhaarNumber, @UserType, @Country, @State, @District, @Tehsil, @Circle, @IsActive, NOW())";

        await _db.ExecuteAsync(insertUserSql, new
        {
            Id = userId,
            Name = AdminName,
            Password = hashedPassword,
            Email = AdminEmail,
            Mobile = AdminMobile,
            AadhaarNumber = "000000000000",
            UserType = "admin",
            country = "India",
            state = "Punjab",
            district = "Ludhiana",
            tehsil = "Doraha",
            circle = "Central",
            IsActive = true
        });

        Console.WriteLine($"Created default admin user with email {AdminEmail}.");
        return userId;
    }

    private async Task<int?> GetAdminRoleIdAsync()
    {
        foreach (var roleKey in AdminRoleKeys)
        {
            var roleId = await _db.ExecuteScalarAsync<int?>(
                "SELECT id FROM roles WHERE LOWER(role_key) = @RoleKey LIMIT 1",
                new { RoleKey = roleKey });

            if (roleId.HasValue)
            {
                return roleId;
            }
        }

        return null;
    }

    private async Task EnsureUserRoleAssignmentAsync(Guid userId, int roleId)
    {
        var roleExists = await _db.ExecuteScalarAsync<bool>(
            @"SELECT EXISTS (
                SELECT 1 FROM user_roles 
                WHERE user_id = @UserId AND role_id = @RoleId
            )",
            new { UserId = userId, RoleId = roleId });

        if (roleExists)
        {
            return;
        }

        await _db.ExecuteAsync(
            "INSERT INTO user_roles (user_id, role_id) VALUES (@UserId, @RoleId)",
            new { UserId = userId, RoleId = roleId });

        Console.WriteLine("Assigned admin role to default admin user.");
    }
}
