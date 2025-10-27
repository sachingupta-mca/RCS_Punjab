using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface IAuditRepository
    {
        Task<IEnumerable<dynamic>> GetDbLogsAsync(string? table, Guid? userId);
        Task<IEnumerable<string>> ListLogFilesAsync();
        Task<string?> ReadLogFileAsync(string relativePath);
    }
}
