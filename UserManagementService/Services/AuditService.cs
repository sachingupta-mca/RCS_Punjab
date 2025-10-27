using AutoMapper;
using UserManagementService.ViewModels;
using UserManagementService.Repositories.Interface;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Services.Interface;

namespace UserManagementService.Services
{
    public class AuditService : IAuditService
    {
        private readonly IAuditRepository _repository;
        public AuditService(IAuditRepository repository) => _repository = repository;

        public Task<IEnumerable<dynamic>> GetDbLogsAsync(string? table, Guid? userId)
            => _repository.GetDbLogsAsync(table, userId);

        public Task<IEnumerable<string>> ListLogFilesAsync() => _repository.ListLogFilesAsync();

        public Task<string?> ReadLogFileAsync(string relativePath) => _repository.ReadLogFileAsync(relativePath);
    }
}