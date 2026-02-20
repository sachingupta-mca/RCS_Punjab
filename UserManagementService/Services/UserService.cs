using AutoMapper;
using System;
using System.Linq;
using UserManagementService.ViewModels;
using UserManagementService.Repositories.Interface;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Services.Interface;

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

        public Task<bool> ValidatePasswordAsync(string password, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                throw new ArgumentException("Password and Confirm Password are required.");
            }
            if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
            {
                throw new ArgumentException("Password and Confirm Password do not match.");
            }
            if (password.Length < 8 || !password.Any(char.IsUpper) ||
                !password.Any(char.IsLower) || !password.Any(char.IsDigit))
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

        public Task<User?> GetUserEntityByIdAsync(Guid userId)
            => _userRepository.GetUserByIdAsync(userId);

        public Task UpdatePasswordAsync(Guid userId, string hashedPassword)
            => _userRepository.UpdatePasswordAsync(userId, hashedPassword);

        public Task UpdateMobileAsync(Guid userId, string Mobile)
            => _userRepository.UpdateMobileAsync(userId, Mobile);

        public Task UpdateEmailIDAsync(Guid userId, string EmailID)
            => _userRepository.UpdateEmailIDAsync(userId, EmailID);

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

        public async Task<PagedResult<UserViewModel>> GetAllUserPagedAsync(
            int page,
            int pageSize,
            string? search,
            bool? isActive
        )
        {
            var (items, total) = await _userRepository.GetAllUserPagedAsync(
                page,
                pageSize,
                search,
                isActive
            );

            return new PagedResult<UserViewModel>
            {
                Items = _mapper.Map<IEnumerable<UserViewModel>>(items ?? Enumerable.Empty<User>()),
                TotalCount = total,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<UserViewModel?> GetUserByIdAsync(Guid userId)
        {
            var users = await _userRepository.GetUserByIdAsync(userId);
            return users == null ? null : _mapper.Map<UserViewModel>(users);
        }
        public async Task<UserViewModel?> GetUserByMobileNumberAsync(string Mobile)
        {
            var users = await _userRepository.GetUserByMobileNumberAsync(Mobile);
            return users == null ? null : _mapper.Map<UserViewModel>(users);
        }
        public async Task<UserViewModel?> GetUserByEmailAsync(string EmailID)
        {
            var users = await _userRepository.GetUserByEmailAsync(EmailID);
            return users == null ? null : _mapper.Map<UserViewModel>(users);
        }
        public async Task<UserViewModel?> GetDeactivateUserByIdAsync(Guid userId)
        {
            var users = await _userRepository.GetDeactivateUserByIdAsync(userId);
            return users == null ? null : _mapper.Map<UserViewModel>(users);
        }

        public async Task<IEnumerable<UserViewModel>> GetUserByNameAsync(string userName)
        {
            var users = await _userRepository.GetUserByNameAsync(userName);
            return users == null ? Enumerable.Empty<UserViewModel>() : _mapper.Map<IEnumerable<UserViewModel>>(users);
        }

        public async Task<UserViewModel> UpdateUserAsync(Guid userId, UserDto dto)
        {
            var user = _mapper.Map<User>(dto);
            user.Id = Guid.NewGuid();
            user.IsActive = true;
            await _userRepository.UpdateByUserAsync(userId, user);
            return _mapper.Map<UserViewModel>(user);
        }
        public async Task<UserViewModel> UpdateAsync(Guid userId, UserDto dto)
        {
            var user = _mapper.Map<User>(dto);
            user.Id = Guid.NewGuid();
            user.IsActive = true;
            await _userRepository.UpdateByUserAsync(userId, user);
            return _mapper.Map<UserViewModel>(user);
        }
        public async Task DeactivateAsync(Guid userId)
        {
            var deactivateRows = await _userRepository.DeactivateUserAsync(userId);
            if (deactivateRows == 0)
            {
                throw new KeyNotFoundException("User not found.");
            }
        }
        public async Task ActivateAsync(Guid userId)
        {
            var deactivateRows = await _userRepository.ActivateUserAsync(userId);
            if (deactivateRows == 0)
            {
                throw new KeyNotFoundException("User not found.");
            }
        }
        
        public async Task DeleteAsync(Guid userId)
        {
            var deletedRows = await _userRepository.DeleteUserAsync(userId);
            if (deletedRows == 0)
            {
                throw new KeyNotFoundException("User not found. ");
            }
        }

    }
}
