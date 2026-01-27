using Dapper;
using System.Data;
using System.Reflection;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;

namespace UserManagementService.Repositories
{
    public class LoginSessionRepository : ILoginSessionRepository
    {
        private readonly IDbConnection _db;
        private readonly IConfiguration _config;


        public LoginSessionRepository(IDbConnection db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        public async Task<Guid> CreateAsync(CreateSessionDto dto)
        {
            var id = Guid.NewGuid();
            await _db.ExecuteAsync(@"
            INSERT INTO login_sessions (id, user_id, target, ip_address, jwt_token, login_time, created_at)
            VALUES (@Id, @UserId, @Target, @IpAddress, @JwtToken, NOW(), NOW())", new { Id = id, dto.UserId, dto.Target, dto.IpAddress, dto.JwtToken });
            return id;
        }

        public async Task EndActiveSessionAsync(Guid userId)
        {
            await _db.ExecuteAsync(@"
            UPDATE login_sessions
            SET is_active = FALSE, logout_time = NOW()
            WHERE user_id = @userId AND is_active = TRUE
        ", new { userId });
        }

        public async Task<LoginSession?> GetActiveSessionByUserAsync(Guid userId)
        {
            return await _db.QueryFirstOrDefaultAsync<LoginSession>(@"
            SELECT * FROM login_sessions
            WHERE user_id = @userId AND is_active = TRUE
            ORDER BY login_time DESC
            LIMIT 1
        ", new { userId });
        }

        public async Task IncrementLoginAttemptAsync(Guid userId, string Target)
        {
            await _db.ExecuteAsync(@"
            UPDATE login_sessions
            SET login_attempt_count = login_attempt_count + 1, last_attempt_time = NOW()
            WHERE user_id = @userId AND target = @Target
        ", new { userId, Target });
        }

        public async Task ResetLoginAttemptsAsync(Guid userId, string Target)
        {
            await _db.ExecuteAsync(@"
            UPDATE login_sessions
            SET login_attempt_count = 0, last_attempt_time = NOW()
            WHERE user_id = @userId AND target = @Target", new { userId, Target });
        }

        public async Task<bool> IsLockedOutAsync(Guid userId, string Target)
        {
            var result = await _db.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT login_attempt_count, last_attempt_time
            FROM login_sessions
            WHERE user_id = @userId AND target = @Target", new { userId, Target });

            if (result == null) return false;

            int attempts = result.login_attempt_count;
            DateTime lastAttempt = result.last_attempt_time;

            return attempts >= Convert.ToInt32(_config["SecuritySettings:MaxLoginAttempts"] ?? "10") 
                && lastAttempt.AddMinutes(Convert.ToInt32(_config["SecuritySettings:LockoutDurationMinutes"] ?? "10")) > DateTime.UtcNow;
        }
    }
}
