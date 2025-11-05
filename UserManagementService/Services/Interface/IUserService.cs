using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.ViewModels;
using UserManagementService.Enums;

namespace UserManagementService.Services.Interface
{
    public interface IUserService
    {
        Task<UserViewModel> RegisterAsync(UserDto dto);
        Task<bool> ValidatePasswordAsync(RegisterDto model);
        Task<UserViewModel?> GetUserByChannelAsync(string target, string channel);
        Task<User?> GetUserEntityByChannelAsync(string target, string channel);
        Task<UserViewModel?> GetUserByEmailOrMobileAsync(string target);
        Task<IEnumerable<UserViewModel>> GetAllUserAsync();
        Task<UserViewModel?> GetUserByIdAsync(Guid userId);
        Task<IEnumerable<UserViewModel>> GetUserByNameAsync(string userName);
    }
}
