using AutoMapper;
using UserManagementService.ViewModels;
using UserManagementService.Repositories.Interface;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Services.Interface;

namespace UserManagementService.Services
{
    public class RoleService : IRoleService
    {
        private readonly IRoleRepository _repo;
        private readonly IMapper _mapper;

        public RoleService(IRoleRepository repo, IMapper mapper)
        {
            _repo = repo;
            _mapper = mapper;
        }

        public async Task<IEnumerable<RoleDto>> GetAllAsync() => _mapper.Map<IEnumerable<RoleDto>>(await _repo.GetAllAsync());
        public async Task<RoleDto?> GetByIdAsync(int id) => _mapper.Map<RoleDto?>(await _repo.GetByIdAsync(id));
        public async Task<RoleDto?> CheckBeforeCreateAsync(string roleName) => _mapper.Map<RoleDto?>(await _repo.CheckBeforeCreateAsync(roleName));
        public async Task<RoleDto?> GetByKeyAsync(string roleKey) => _mapper.Map<RoleDto?>(await _repo.GetByKeyAsync(roleKey));
        public async Task CreateAsync(RoleDto dto) => await _repo.CreateAsync(_mapper.Map<Role>(dto));
        
        public async Task UpdateAsync(int id, RoleDto dto)
        {
            var role = _mapper.Map<Role>(dto);
            role.Id = id;
            await _repo.UpdateAsync(role);
        }
        public async Task DeleteAsync(int id) => await _repo.DeleteAsync(id);

        public async Task<bool> UserHasPermission(Guid userId, string permissionKey)
        {
            return await _repo.UserHasPermission(userId, permissionKey);
        }
    }
}
