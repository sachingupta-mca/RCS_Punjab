using UserManagementService.DTOs;
using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface ILoginSessionRepository
    {
        Task<Guid> CreateAsync(CreateSessionDto dto);
        Task EndActiveSessionAsync(Guid userId);
        Task<LoginSession?> GetActiveSessionByUserAsync(Guid userId);
        Task IncrementLoginAttemptAsync(Guid userId, string Target);
        Task ResetLoginAttemptsAsync(Guid userId, string Target);
        Task<bool> IsLockedOutAsync(Guid userId, string Target);
    }
}
