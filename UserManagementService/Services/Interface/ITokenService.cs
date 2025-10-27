using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.ViewModels;

namespace UserManagementService.Services.Interface
{
    public interface ITokenService
    {
        string GenerateToken(Guid userId);
        Task<AuthResponse> GenerateJwtAndRefreshToken(RefreshToken tokenRecord, string ipAddress);
        Task<AuthResponse> GenerateJwtAndRefreshToken(Guid userId, string ipAddress);
        Task<RefreshToken?> GetByTokenAsync(string token);
        Task AddAsync(RefreshToken token);
        Task InvalidateAsync(Guid tokenId);
        Task InvalidateByUserAndJtiAsync(Guid userId, string jti);
        Task InvalidateAllForUserAsync(Guid userId);
    }
}
