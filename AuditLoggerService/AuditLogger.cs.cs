using Dapper;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Data;

namespace AuditLoggerService
{
    public class AuditLogger : IAuditLogger
    {
        private readonly IDbConnection _db;
        private readonly ILogger<AuditLogger> _logger;
        private readonly string baseLogPath = Path.Combine("logs", "audit");

        public AuditLogger(IDbConnection db, ILogger<AuditLogger> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task LogAsync(string table, string operation, object? oldData, object? newData, Guid? userId)
        {
            var timestamp = DateTime.UtcNow;
            var logEntry = new
            {
                table,
                operation,
                timestamp,
                old = oldData,
                @new = newData,
                by_user = userId
            };

            string year = timestamp.Year.ToString();
            string month = timestamp.Month.ToString("D2");
            string day = timestamp.Day.ToString("D2");
            string folderPath = Path.Combine(baseLogPath, year, month, day);
            Directory.CreateDirectory(folderPath);

            string filename = Path.Combine(folderPath, $"{table}.jsonl");
            await File.AppendAllTextAsync(filename, System.Text.Json.JsonSerializer.Serialize(logEntry) + "\n");

            try
            {
                var recordId = newData?.GetType().GetProperty("Id")?.GetValue(newData)?.ToString()
                               ?? oldData?.GetType().GetProperty("Id")?.GetValue(oldData)?.ToString()
                               ?? Guid.NewGuid().ToString();

                var sql = @"INSERT INTO audit_logs (table_name, record_id, operation, old_data, new_data, changed_at, changed_by)
                    VALUES (@Table, @Id, @Operation, @Old::jsonb, @New::jsonb, @Time, @By)";

                await _db.ExecuteAsync(sql, new
                {
                    Table = table,
                    Id = recordId,
                    Operation = operation,
                    Old = oldData == null ? null : JsonConvert.SerializeObject(oldData),
                    New = newData == null ? null : JsonConvert.SerializeObject(newData),
                    Time = timestamp,
                    By = userId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write audit log entry for table {Table} and operation {Operation}", table, operation);
                throw;
            }
        }
    }
}
