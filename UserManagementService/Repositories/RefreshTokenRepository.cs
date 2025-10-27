using Dapper;
using System.Data;
using System.Reflection;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;

namespace UserManagementService.Repositories
{
    public class RefreshTokenRepository : IRefreshTokenRepository
    {
        private readonly IDbConnection _db;

        public RefreshTokenRepository(IDbConnection db)
        {
            _db = db;
        }

        public async Task<RefreshToken?> GetByTokenAsync(string token)
        {
            return await _db.QueryFirstOrDefaultAsync<RefreshToken>(
                "SELECT * FROM refresh_tokens WHERE token = @token", new { token });
        }

        public async Task AddAsync(RefreshToken token)
        {
            const string sql = @"
        INSERT INTO refresh_tokens (id, user_id, token, expires_at, is_revoked, created_at, created_by_ip)
        VALUES (@Id, @UserId, @Token, @ExpiresAt, @IsRevoked, @CreatedAt, @CreatedByIp)";
            await _db.ExecuteAsync(sql, token);
        }

        public async Task InvalidateAsync(Guid tokenId)
        {
            await _db.ExecuteAsync(
                "UPDATE refresh_tokens SET is_revoked = TRUE WHERE id = @tokenId", new { tokenId });
        }

        public async Task InvalidateByUserAndJtiAsync(Guid userId, string jti)
        {
            const string sql = @"
            UPDATE refresh_tokens
            SET is_revoked = TRUE
            WHERE user_id = @userId AND token LIKE '%' || @jti || '%'"; // assumes jti is part of token or stored separately

            await _db.ExecuteAsync(sql, new { userId, jti });
        }

        public async Task InvalidateAllForUserAsync(Guid userId)
        {
            await _db.ExecuteAsync("UPDATE refresh_tokens SET is_revoked = TRUE WHERE user_id = @userId", new { userId });
        }
    }
}
