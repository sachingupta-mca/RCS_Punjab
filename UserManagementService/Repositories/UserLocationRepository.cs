using Dapper;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;

namespace UserManagementService.Repositories
{
    public class UserLocationRepository : IUserLocationRepository
    {
        private readonly IDbConnection _db;

        public UserLocationRepository(IDbConnection db)
        {
            _db = db;
        }

        public Task<IEnumerable<UserLocationAssignment>> GetByUserIdAsync(Guid userId)
        {
            const string sql = @"
                SELECT id AS Id,
                       user_id AS UserId,
                       location_type AS LocationType,
                       location_id AS LocationId
                FROM user_location_assignments
                WHERE user_id = @UserId
                ORDER BY location_type, location_id";

            return _db.QueryAsync<UserLocationAssignment>(sql, new { UserId = userId });
        }

        public async Task ReplaceAssignmentsAsync(Guid userId, IEnumerable<UserLocationAssignment> assignments)
        {
            // Use a transaction to delete-then-insert atomically
            if (_db.State != ConnectionState.Open)
                _db.Open();

            using var tx = _db.BeginTransaction();
            try
            {
                const string deleteSql = @"DELETE FROM user_location_assignments WHERE user_id = @UserId";
                await _db.ExecuteAsync(deleteSql, new { UserId = userId }, tx);

                const string insertSql = @"
                    INSERT INTO user_location_assignments (user_id, location_type, location_id)
                    VALUES (@UserId, @LocationType, @LocationId)";

                foreach (var a in assignments)
                {
                    a.UserId = userId;
                    await _db.ExecuteAsync(insertSql, a, tx);
                }

                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public Task DeleteByUserIdAsync(Guid userId)
        {
            const string sql = @"DELETE FROM user_location_assignments WHERE user_id = @UserId";
            return _db.ExecuteAsync(sql, new { UserId = userId });
        }
    }
}
