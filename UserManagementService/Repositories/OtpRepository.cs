using System.Collections.Generic;
using Dapper;
using System.Data;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Enums;

namespace UserManagementService.Repositories
{
    public class OtpRepository : IOtpRepository
    {
        private readonly IDbConnection _db;
        public OtpRepository(IDbConnection db) => _db = db;

        public async Task SaveOtpAsync(OtpEntry entry)
        {
            entry.Id = Guid.NewGuid();
            entry.CreatedAt = DateTime.UtcNow;
            await _db.ExecuteAsync("INSERT INTO otps (id, target, channel, otp, ip_address, is_verified, created_at) VALUES (@Id, @Target, @Channel, @Otp, @IPAddress, false, @CreatedAt)", entry);
        }
        public async Task<IEnumerable<OtpEntry>> GetOtpsInLast24HoursAsync(string target, string channel)
        {
            return await _db.QueryAsync<OtpEntry>(
                "SELECT * FROM otps WHERE target = @target AND channel = @channel AND created_at >= NOW() - INTERVAL '24 HOURS' ORDER BY created_at DESC",
                new { target, channel });
        }
        public async Task<OtpEntry?> GetLatestPasswordAsync(string target)
        {
            return await _db.QueryFirstOrDefaultAsync<OtpEntry>("SELECT * FROM users WHERE target = @target AND is_verified = false ORDER BY created_at DESC LIMIT 1", new { target });
        }
        public async Task<OtpEntry?> GetLatestOtpAsync(string target, string channel, string otp)
        {
            return await _db.QueryFirstOrDefaultAsync<OtpEntry>("SELECT * FROM otps WHERE target = @target AND channel = @channel AND is_verified = false ORDER BY created_at DESC LIMIT 1", new { target, channel });
        }

        public async Task MarkVerifiedAsync(Guid id)
        {
            await _db.ExecuteAsync("UPDATE otps SET is_verified = true WHERE id = @id", new { id });
        }
    }
}
