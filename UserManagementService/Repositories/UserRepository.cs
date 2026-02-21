using System;
using System.Collections.Generic;
using Dapper;
using System.Data;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Enums;

namespace UserManagementService.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly IDbConnection _db;

        public UserRepository(IDbConnection db)
        {
            _db = db;
        }

        public async Task CreateUserAsync(User user)
        {
            if (string.IsNullOrWhiteSpace(user.Password))
            {
                throw new ArgumentException("Password must be provided.", nameof(user));
            }

            if (user.Id == Guid.Empty)
            {
                user.Id = Guid.NewGuid();
            }

            var normalizedEmail = NormalizeOptionalValue(user.Email);
            var normalizedMobile = NormalizeOptionalValue(user.Mobile);

            const string sql = @"INSERT INTO users (id, name, password, email, mobile, aadhaar_number, country, state, division, district, block, circle, is_active, created_at)
                    VALUES (@Id, @Name, @Password, @Email, @Mobile, @AadhaarNumber, @Country, @State, @Division, @District, @Block, @Circle, @IsActive, NOW())";

            await _db.ExecuteAsync(sql, new
            {
                user.Id,
                user.Name,
                user.Password,
                Email = normalizedEmail,
                Mobile = normalizedMobile,
                user.AadhaarNumber,
                user.Country,
                user.State,
                user.Division,
                user.District,
                user.Block,
                user.Circle,
                user.IsActive
            });
        }

        public async Task<User?> GetUserByChannelAsync(string target, string channel)
        {
            var normalizedTarget = NormalizeTarget(target);

            if (channel == OtpChannel.mobile.ToString())
            {
                
                var sql = "SELECT * FROM users WHERE is_active = true and mobile = @Mobile";
                return await _db.QueryFirstOrDefaultAsync<User>(sql, new { mobile = normalizedTarget });
            }
            else if (channel == OtpChannel.email.ToString())
            {
                var sql = "SELECT * FROM users WHERE is_active = true and email = @Email";
                return await _db.QueryFirstOrDefaultAsync<User>(sql, new { email = normalizedTarget });
            }
            else
            {
                throw new Exception("Invalid Data!");
            }
            
        }
        public async Task<User?> GetUserByEmailOrMobileAsync(string target)
        {
            var normalizedTarget = NormalizeTarget(target);
            var sql = "SELECT * FROM users WHERE is_active = true and (email = @Target OR mobile = @Target)";
            return await _db.QueryFirstOrDefaultAsync<User>(sql, new { Target = normalizedTarget });
        }

        public async Task UpdatePasswordAsync(Guid userId, string hashedPassword)
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("User identifier is required.", nameof(userId));
            }

            if (string.IsNullOrWhiteSpace(hashedPassword))
            {
                throw new ArgumentException("Password hash must be provided.", nameof(hashedPassword));
            }

            const string sql = "UPDATE users SET password = @Password WHERE id = @Id";
            var affectedRows = await _db.ExecuteAsync(sql, new { Id = userId, Password = hashedPassword });

            if (affectedRows == 0)
            {
                throw new InvalidOperationException("Password update failed because the user was not found.");
            }
        }

        public async Task UpdateMobileAsync(Guid userId, string Mobile)
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("User identifier is required.", nameof(userId));
            }

            if (string.IsNullOrWhiteSpace(Mobile))
            {
                throw new ArgumentException("Mobile must be provided.", nameof(Mobile));
            }

            const string sql = "UPDATE users SET mobile = @Mobile WHERE id = @Id";
            var affectedRows = await _db.ExecuteAsync(sql, new { Id = userId, mobile = Mobile });

            if (affectedRows == 0)
            {
                throw new InvalidOperationException("Mobile update failed because the user was not found.");
            }
        }

        public async Task UpdateEmailIDAsync(Guid userId, string EmailID)
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("User identifier is required.", nameof(userId));
            }

            if (string.IsNullOrWhiteSpace(EmailID))
            {
                throw new ArgumentException("EmailID must be provided.", nameof(EmailID));
            }

            const string sql = "UPDATE users SET email = @EmailID WHERE id = @Id";
            var affectedRows = await _db.ExecuteAsync(sql, new { Id = userId, email = EmailID });

            if (affectedRows == 0)
            {
                throw new InvalidOperationException("EmailID update failed because the user was not found.");
            }
        }

        public async Task<IEnumerable<User>> GetAllUserAsync()
        {
            // var sql = $"SELECT * FROM users Where is_active = true";
            var sql = @"
                SELECT users.*, 
                    (SELECT string_agg(r.role_name, ',') 
                     FROM user_roles ur 
                     JOIN roles r ON ur.role_id = r.id 
                     WHERE ur.user_id = users.id) AS RolesString
                FROM users";

            return await _db.QueryAsync<User>(sql);
        }

        public async Task<(IEnumerable<User> Items, int TotalCount)> GetAllUserPagedAsync(
            int page,
            int pageSize,
            string? search,
            bool? isActive
        )
        {
            var normalizedSearch = string.IsNullOrWhiteSpace(search)
                ? null
                : $"%{search.Trim().ToLowerInvariant()}%";

            var whereClauses = new List<string> { "1=1" };
            var parameters = new DynamicParameters();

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
            var itemsSql = $@"
                SELECT users.*, 
                    (SELECT string_agg(r.role_name, ',') 
                     FROM user_roles ur 
                     JOIN roles r ON ur.role_id = r.id 
                     WHERE ur.user_id = users.id) AS RolesString
                FROM users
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

        public async Task<User?> GetUserByIdAsync(Guid userId)
        {
            var sql = $"SELECT * FROM users where is_active = true and id = @userId";

            return await _db.QueryFirstOrDefaultAsync<User>(sql, new { userId = userId });
        }
        public async Task<User?> GetUserByMobileNumberAsync(string Mobile)
        {
            var sql = $"SELECT * FROM users where is_active = true and mobile = @mobile";

            return await _db.QueryFirstOrDefaultAsync<User>(sql, new { mobile = Mobile });
        }
        public async Task<User?> GetUserByEmailAsync(string EmailID)
        {
            var sql = $"SELECT * FROM users where is_active = true and email = @emailid";

            return await _db.QueryFirstOrDefaultAsync<User>(sql, new { emailid = EmailID });
        }
        public async Task<User?> GetDeactivateUserByIdAsync(Guid userId)
        {
            var sql = $"SELECT * FROM users where is_active = false and id = @userId";

            return await _db.QueryFirstOrDefaultAsync<User>(sql, new { userId = userId });
        }

        public async Task<IEnumerable<User>> GetUserByNameAsync(string userName)
        {
            var sql = $"SELECT * FROM users where is_active = true and name = @userName";

            return await _db.QueryAsync<User>(sql, new { userName = userName });
        }

        public async Task UpdateUserAsync(Guid userId, User user)
        {
            const string sql = "UPDATE users SET name = @Name, aadhaar_number = @AadhaarNumber, state = @State, division = @Division, district = @District, block = @Block, circle = @Circle WHERE id = @UserId";
            var affectedRows = await _db.ExecuteAsync(sql, new { UserId = userId, Name = user.Name, AadhaarNumber = user.AadhaarNumber, State = user.State, Division = user.Division, District = user.District, Block = user.Block, Circle = user.Circle });

            if (affectedRows == 0)
            {
                throw new InvalidOperationException("User Update failed because the user was not found.");
            }
        }
        public async Task UpdateByUserAsync(Guid userId, User user)
        {
            const string sql = "UPDATE users SET name = @Name, aadhaar_number = COALESCE(NULLIF(@AadhaarNumber, ''), aadhaar_number), state = @State, division = @Division, district = @District, block = @Block, circle = @Circle WHERE id = @UserId";
            var affectedRows = await _db.ExecuteAsync(sql, new { UserId = userId, Name = user.Name, AadhaarNumber = user.AadhaarNumber, State = user.State, Division = user.Division, District = user.District, Block = user.Block, Circle = user.Circle });

            if (affectedRows == 0)
            {
                throw new InvalidOperationException("User Update failed because the user was not found.");
            }
        }
        public async Task<int> DeactivateUserAsync(Guid userId)
        {
            const string sql = "UPDATE users SET is_active = false WHERE id = @UserId";
            return await _db.ExecuteAsync(sql, new { UserId = userId });
        }
        public async Task<int> ActivateUserAsync(Guid userId)
        {
            const string sql = "UPDATE users SET is_active = true WHERE id = @UserId";
            return await _db.ExecuteAsync(sql, new { UserId = userId });
        }
        public async Task<int> DeleteUserAsync(Guid userId)
        {
            const string sql = "DELETE FROM users WHERE id = @UserId";
            return await _db.ExecuteAsync(sql, new { UserId = userId });
        }

        private static string? NormalizeOptionalValue(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();
            if (trimmed.Equals("null", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("[null]", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return trimmed;
        }

        private static string NormalizeTarget(string value)
        {
            var normalized = NormalizeOptionalValue(value);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                throw new ArgumentException("Target is required.", nameof(value));
            }

            return normalized;
        }
    }
}
