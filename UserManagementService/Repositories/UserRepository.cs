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

            const string sql = @"INSERT INTO users (id, name, password, email, mobile, aadhaar_number, user_type, locality, city, state, country, is_active, created_at)
                    VALUES (@Id, @Name, @Password, @Email, @Mobile, @AadhaarNumber, @UserType, @Locality, @City, @State, @Country, @IsActive, NOW())";

            await _db.ExecuteAsync(sql, new
            {
                user.Id,
                user.Name,
                user.Password,
                user.Email,
                user.Mobile,
                user.AadhaarNumber,
                user.UserType,
                user.Locality,
                user.City,
                user.State,
                user.Country,
                user.IsActive
            });
        }

        public async Task<User?> GetUserByChannelAsync(string target, string channel)
        {
            if (channel == OtpChannel.mobile.ToString())
            {
                
                var sql = "SELECT * FROM users WHERE is_active = true and mobile = @Mobile";
                return await _db.QueryFirstOrDefaultAsync<User>(sql, new { mobile = target });
            }
            else if (channel == OtpChannel.email.ToString())
            {
                var sql = "SELECT * FROM users WHERE is_active = true and email = @Email";
                return await _db.QueryFirstOrDefaultAsync<User>(sql, new { email = target });
            }
            else
            {
                throw new Exception("Invalid Data!");
            }
            
        }
        public async Task<User?> GetUserByEmailOrMobileAsync(string target)
        {
            var sql = "SELECT * FROM users WHERE is_active = true and (email = @Target OR mobile = @Target)";
            return await _db.QueryFirstOrDefaultAsync<User>(sql, new { Target = target });
        }
        public async Task<IEnumerable<User>> GetAllUserAsync()
        {
            var sql = $"SELECT * FROM users Where is_active = true";

            return await _db.QueryAsync<User>(sql);
        }

        public async Task<User?> GetUserByIdAsync(Guid userId)
        {
            var sql = $"SELECT * FROM users where is_active = true and id = @userId";

            return await _db.QueryFirstOrDefaultAsync<User>(sql, new { userId = userId });
        }

        public async Task<IEnumerable<User>> GetUserByNameAsync(string userName)
        {
            var sql = $"SELECT * FROM users where is_active = true and name = @userName";

            return await _db.QueryAsync<User>(sql, new { userName = userName });
        }
    }
}
