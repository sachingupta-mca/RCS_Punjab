using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.ViewModels;
using UserManagementService.Enums;

namespace UserManagementService.Services.Interface
{
    public interface IUserService
    {
        Task<UserViewModel> RegisterAsync(UserDto dto);
        Task<bool> ValidatePasswordAsync(string password, string confirmPassword);
        Task<UserViewModel?> GetUserByChannelAsync(string target, string channel);
        Task<User?> GetUserEntityByChannelAsync(string target, string channel);
        Task<User?> GetUserEntityByIdAsync(Guid userId);
        Task UpdatePasswordAsync(Guid userId, string hashedPassword);
        Task UpdateMobileAsync(Guid userId, string Mobile);
        Task UpdateEmailIDAsync(Guid userId, string EmailID);
        Task<UserViewModel?> GetUserByEmailOrMobileAsync(string target);
        Task<IEnumerable<UserViewModel>> GetAllUserAsync();
        Task<PagedResult<UserViewModel>> GetAllUserPagedAsync(
            int page,
            int pageSize,
            string? search,
            bool? isActive
        );
        Task<UserViewModel?> GetUserByIdAsync(Guid userId);
        Task<UserViewModel?> GetUserByMobileNumberAsync(string Mobile);
        Task<UserViewModel?> GetUserByEmailAsync(string EmailID);
        Task<UserViewModel?> GetDeactivateUserByIdAsync(Guid userId);
        Task<IEnumerable<UserViewModel>> GetUserByNameAsync(string userName);
        Task<UserViewModel> UpdateUserAsync(Guid userId, UserDto dto);
        Task<UserViewModel> UpdateAsync(Guid userId, UserDto dto);
        Task DeactivateAsync(Guid userId);
        Task ActivateAsync(Guid userId);
        Task DeleteAsync(Guid userId);
    }
}
