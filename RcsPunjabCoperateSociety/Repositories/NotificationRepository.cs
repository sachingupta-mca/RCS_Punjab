using Dapper;
using System;
using System.Data;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly IDbConnection _connection;

        public NotificationRepository(IDbConnection connection)
        {
            _connection = connection;
        }

        public async Task CreateAsync(
            Guid? userId,
            Guid? societyId,
            string title,
            string message,
            string referenceType,
            Guid referenceId,
            string? actionUrl)
        {
            var sql = @"
                INSERT INTO notifications
                (user_id, society_id, title, message, reference_type, reference_id, action_url)
                VALUES
                (@UserId, @SocietyId, @Title, @Message, @ReferenceType, @ReferenceId, @ActionUrl);
            ";

            await _connection.ExecuteAsync(sql, new
            {
                UserId = userId,
                SocietyId = societyId,
                Title = title,
                Message = message,
                ReferenceType = referenceType,
                ReferenceId = referenceId,
                ActionUrl = actionUrl
            });
        }
    }
}
