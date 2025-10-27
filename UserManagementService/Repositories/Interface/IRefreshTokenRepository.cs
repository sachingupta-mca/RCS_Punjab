using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface IRefreshTokenRepository
    {
        Task<RefreshToken?> GetByTokenAsync(string token);
        Task AddAsync(RefreshToken token);
        Task InvalidateAsync(Guid tokenId);
        Task InvalidateByUserAndJtiAsync(Guid userId, string jti);
        Task InvalidateAllForUserAsync(Guid userId);
    }
}
