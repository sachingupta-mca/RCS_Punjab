using Dapper;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class AuditTypeMasterRepository : IAuditTypeMasterRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public AuditTypeMasterRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<IEnumerable<AuditTypeMaster>> GetAllAsync()
        {
            const string sql = @"
                SELECT id as Id, name as Name, hindi_name as HindiName, local_name as LocalName
                FROM audit_types_master 
                ORDER BY id";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<AuditTypeMaster>(sql);
        }

        public async Task<AuditTypeMaster?> GetByIdAsync(int id)
        {
            const string sql = @"
                SELECT id as Id, name as Name, hindi_name as HindiName, local_name as LocalName
                FROM audit_types_master 
                WHERE id = @Id";
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<AuditTypeMaster>(sql, new { Id = id });
        }
    }
}
