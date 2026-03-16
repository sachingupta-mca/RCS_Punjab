using Dapper;
using System;
using System.Data;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class DashboardTaskRepository : IDashboardTaskRepository
    {
        private readonly IDbConnection _connection;

        public DashboardTaskRepository(IDbConnection connection)
        {
            _connection = connection;
        }

        public async Task CreateAsync(
            Guid societyId,
            string taskType,
            Guid referenceId,
            string title,
            string description)
        {
            var sql = @"
                INSERT INTO dashboard_tasks
                (society_id, task_type, reference_id, title, description)
                VALUES
                (@SocietyId, @TaskType, @ReferenceId, @Title, @Description);
            ";

            await _connection.ExecuteAsync(sql, new
            {
                SocietyId = societyId,
                TaskType = taskType,
                ReferenceId = referenceId,
                Title = title,
                Description = description
            });
        }
    }
}
