using Dapper;
using System.Data;
using System.Reflection;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;

namespace UserManagementService.Repositories
{
    public class AuditRepository : IAuditRepository
    {
        private readonly IDbConnection _db;
        private readonly string basePath = Path.Combine("logs", "audit");

        public AuditRepository(IDbConnection db) => _db = db;

        public async Task<IEnumerable<dynamic>> GetDbLogsAsync(string? table, Guid? userId)
        {
            var sql = "SELECT * FROM audit_logs WHERE 1=1" +
                      (table != null ? " AND table_name = @table" : "") +
                      (userId != null ? " AND changed_by = @userId" : "") +
                      " ORDER BY changed_at DESC LIMIT 100";
            return await _db.QueryAsync(sql, new { table, userId });
        }

        public Task<IEnumerable<string>> ListLogFilesAsync()
        {
            if (!Directory.Exists(basePath)) return Task.FromResult(Enumerable.Empty<string>());
            var files = Directory.GetFiles(basePath, "*.jsonl", SearchOption.AllDirectories);
            return Task.FromResult(files.AsEnumerable());
        }

        public Task<string?> ReadLogFileAsync(string relativePath)
        {
            var path = Path.Combine(basePath, relativePath);
            return Task.FromResult(File.Exists(path) ? File.ReadAllText(path) : null);
        }
    }
}
