using System;
using UserManagementService.Entities;
using UserManagementService.Enums;

namespace UserManagementService.Repositories.Interface
{
    public interface IUserRepository
    {
        Task CreateUserAsync(User user);
        Task<User?> GetUserByChannelAsync(string target, string channel);
        Task<User?> GetUserByEmailOrMobileAsync(string target);
        Task UpdatePasswordAsync(Guid userId, string hashedPassword);
        Task UpdateMobileAsync(Guid userId, string Mobile);
        Task UpdateEmailIDAsync(Guid userId, string EmailID);
        Task<IEnumerable<User>> GetAllUserAsync();
        Task<(IEnumerable<User> Items, int TotalCount)> GetAllUserPagedAsync(
            int page,
            int pageSize,
            string? search,
            bool? isActive
        );
        Task<User?> GetUserByIdAsync(Guid userId);
        Task<User?> GetUserByMobileNumberAsync(string Mobile);
        Task<User?> GetUserByEmailAsync(string EmailID);
        Task<User?> GetDeactivateUserByIdAsync(Guid userId);
        Task<IEnumerable<User>> GetUserByNameAsync(string userName);
        Task UpdateUserAsync(Guid userId, User user);
        Task UpdateByUserAsync(Guid userId, User user);
        Task<int> DeactivateUserAsync(Guid userId);
        Task<int> ActivateUserAsync(Guid userId);
        Task<int> DeleteUserAsync(Guid userId);
    }
}
