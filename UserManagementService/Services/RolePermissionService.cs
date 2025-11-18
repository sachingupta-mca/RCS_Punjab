using AutoMapper;
using UserManagementService.ViewModels;
using UserManagementService.Repositories.Interface;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Services.Interface;

namespace UserManagementService.Services
{
    public class RolePermissionService : IRolePermissionService
    {
        private readonly IRolePermissionRepository _repository;
        private readonly IMapper _mapper;

        public RolePermissionService(IRolePermissionRepository repository, IMapper mapper)
        {
            _repository = repository;
            _mapper = mapper;
        }

        public async Task<IEnumerable<PermissionDto>> GetPermissionsForRoleAsync(int roleId)
        {
            var permissions = await _repository.GetPermissionsByRoleId(roleId);
            return _mapper.Map<IEnumerable<PermissionDto>>(permissions);
        }

        public async Task<IEnumerable<PermissionDto>> GetPermissionsForUserAsync(Guid userId)
        {
            var permissions = await _repository.GetPermissionsByUserId(userId);
            return _mapper.Map<IEnumerable<PermissionDto>>(permissions);
        }

        public async Task AssignPermissionAsync(int roleId, Guid permissionId)
        => await _repository.AssignPermissionAsync(roleId, permissionId);

        public async Task AssignPermissionsAsync(int roleId, IEnumerable<Guid> permissionIds)
            => await _repository.AssignPermissionsAsync(roleId, permissionIds);

        public async Task RemovePermissionAsync(int roleId, Guid permissionId)
            => await _repository.RemovePermissionAsync(roleId, permissionId);

        public async Task RemovePermissionsAsync(int roleId, IEnumerable<Guid> permissionIds)
            => await _repository.RemovePermissionsAsync(roleId, permissionIds);
    }
}
