using AutoMapper;
using UserManagementService.ViewModels;
using UserManagementService.Repositories.Interface;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Services.Interface;
using System.Threading.Channels;
using UserManagementService.Enums;

namespace UserManagementService.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;

        public UserService(IUserRepository userRepository, IMapper mapper)
        {
            _userRepository = userRepository;
            _mapper = mapper;
        }

        public async Task<UserViewModel> RegisterAsync(UserDto dto)
        {
            var user = _mapper.Map<User>(dto);
            user.Id = Guid.NewGuid();
            user.IsActive = true;
            await _userRepository.CreateUserAsync(user);
            return _mapper.Map<UserViewModel>(user);
        }

        public Task<bool> ValidatePasswordAsync(RegisterDto model)
        {
            if (string.IsNullOrWhiteSpace(model.Password) || string.IsNullOrWhiteSpace(model.ConfirmPassword))
            {
                throw new ArgumentException("Password and Confirm Password are required.");
            }
            if (model.Password != model.ConfirmPassword)
            {
                throw new ArgumentException("Password and Confirm Password do not match.");
            }
            if (model.Password.Length < 8 || !model.Password.Any(char.IsUpper) ||
                !model.Password.Any(char.IsLower) || !model.Password.Any(char.IsDigit))
            {
                throw new ArgumentException("Password must be at least 8 characters long and include uppercase, lowercase, and a number.");
            }
            return Task.FromResult(true);
        }

        public async Task<UserViewModel?> GetUserByChannelAsync(string target, string channel)
        {
            var user = await _userRepository.GetUserByChannelAsync(target, channel);
            return user == null ? null : _mapper.Map<UserViewModel>(user);
        }

        public Task<User?> GetUserEntityByChannelAsync(string target, string channel)
            => _userRepository.GetUserByChannelAsync(target, channel);

        public async Task<UserViewModel?> GetUserByEmailOrMobileAsync(string target)
        {
            var user = await _userRepository.GetUserByEmailOrMobileAsync(target);
            return user == null ? null : _mapper.Map<UserViewModel>(user);
        }

        public async Task<IEnumerable<UserViewModel>> GetAllUserAsync()
        {
            var users = await _userRepository.GetAllUserAsync();
            return users == null ? Enumerable.Empty<UserViewModel>() : _mapper.Map<IEnumerable<UserViewModel>>(users);
        }

        public async Task<UserViewModel?> GetUserByIdAsync(Guid userId)
        {
            var users = await _userRepository.GetUserByIdAsync(userId);
            return users == null ? null : _mapper.Map<UserViewModel>(users);
        }

        public async Task<IEnumerable<UserViewModel>> GetUserByNameAsync(string userName)
        {
            var users = await _userRepository.GetUserByNameAsync(userName);
            return users == null ? Enumerable.Empty<UserViewModel>() : _mapper.Map<IEnumerable<UserViewModel>>(users);
        }

    }
}
