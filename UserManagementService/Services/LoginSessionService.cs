using Dapper;
using System.Data;
using System.Reflection;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services.Interface;

namespace UserManagementService.Services
{
    public class LoginSessionService : ILoginSessionService
    {
        private readonly ILoginSessionRepository _loginSessionRepository;

        public LoginSessionService(ILoginSessionRepository loginSessionRepository)
        {
            _loginSessionRepository = loginSessionRepository;
        }

        public async Task<Guid> CreateAsync(CreateSessionDto dto)
        {
            return await _loginSessionRepository.CreateAsync(dto);
        }

        public async Task EndActiveSessionAsync(Guid userId)
        {
            await _loginSessionRepository.EndActiveSessionAsync(userId);
        }

        public async Task<LoginSession?> GetActiveSessionByUserAsync(Guid userId)
        {
            return await _loginSessionRepository.GetActiveSessionByUserAsync(userId);
        }

        public async Task IncrementLoginAttemptAsync(Guid userId, string Target)
        {
            await _loginSessionRepository.IncrementLoginAttemptAsync(userId, Target);
        }

        public async Task<bool> IsLockedOutAsync(Guid userId, string Target)
        {
            return await _loginSessionRepository.IsLockedOutAsync(userId, Target);
        }

        public async Task ResetLoginAttemptsAsync(Guid userId, string deviceId)
        {
            await _loginSessionRepository.ResetLoginAttemptsAsync(userId, deviceId);
        }
    }
}
