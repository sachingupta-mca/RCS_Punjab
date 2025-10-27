using UserManagementService.Entities;
using UserManagementService.Enums;

namespace UserManagementService.Repositories.Interface
{
    public interface IUserRepository
    {
        Task CreateUserAsync(User user);
        Task<User?> GetUserByChannelAsync(string target, string channel);
        Task<User?> GetUserByEmailOrMobileAsync(string target);
        Task<IEnumerable<User>> GetAllUserAsync();
        Task<User?> GetUserByIdAsync(Guid userId);
        Task<IEnumerable<User>> GetUserByNameAsync(string userName);
    }
}
