using AutoMapper;
using UserManagementService.ViewModels;
using UserManagementService.Repositories.Interface;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Services.Interface;

namespace UserManagementService.Services
{

    public class UserRoleService : IUserRoleService
    {
        private readonly IUserRoleRepository _repository;
        private readonly IMapper _mapper;

        public UserRoleService(IUserRoleRepository repository, IMapper mapper) 
        {
            _repository = repository;
            _mapper = mapper;
        }

        public async Task AssignRoleAsync(Guid userId, int roleId)
            => await _repository.AssignRoleAsync(userId, roleId);

        public async Task RemoveRoleAsync(Guid userId, int roleId)
            => await _repository.RemoveRoleAsync(userId, roleId);

        public async Task<IEnumerable<RoleDto>> GetRolesForUserAsync(Guid userId)
        {
            var roles = await _repository.GetRolesByUserId(userId);
            return _mapper.Map<IEnumerable<RoleDto>>(roles);
        }

        public async Task<(int HierarchyLevel, string ScopeLevel)> GetUserHighestRoleInfo(Guid userId)
        {
            return await _repository.GetUserHighestRoleInfo(userId);
        }

        public async Task<IEnumerable<UserViewModel>> GetUsersUnderScope(Guid actorUserId, string scopeLevel)
        {
            var users = await _repository.GetUsersUnderScope(actorUserId, scopeLevel);
            return users == null ? Enumerable.Empty<UserViewModel>() : _mapper.Map<IEnumerable<UserViewModel>>(users);
        }
    }
}
