using UserManagementService.DTOs;
using UserManagementService.ViewModels;

namespace UserManagementService.Services.Interface
{
    public interface IAuditService
    {
        Task<IEnumerable<dynamic>> GetDbLogsAsync(string? table, Guid? userId);
        Task<IEnumerable<string>> ListLogFilesAsync();
        Task<string?> ReadLogFileAsync(string relativePath);
    }
}
