using Dapper;
using System.Data;
using System.Reflection;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;

namespace UserManagementService.Repositories
{
    public class SessionEventRepository : ISessionEventRepository
    {
        private readonly IDbConnection _db;

        public SessionEventRepository(IDbConnection db)
        {
            _db = db;
        }

        public async Task LogEventAsync(SessionEventDto dto)
        {
            await _db.ExecuteAsync(@"
            INSERT INTO session_events (id, event_type, actor_user_id, target_user_id, ip_address, reason, created_at)
            VALUES (@Id, @EventType, @ActorUserId, @TargetUserId, @IpAddress, @Reason, NOW())", new
            {
                Id = Guid.NewGuid(),
                dto.EventType,
                dto.ActorUserId,
                dto.TargetUserId,
                dto.Target,
                dto.IpAddress,
                dto.Reason
            });
        }
    }
}
