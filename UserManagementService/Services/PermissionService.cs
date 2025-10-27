using AutoMapper;
using UserManagementService.ViewModels;
using UserManagementService.Repositories.Interface;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Services.Interface;

namespace UserManagementService.Services
{
    public class PermissionService : IPermissionService
    {
        private readonly IPermissionRepository _repo;
        private readonly IMapper _mapper;

        public PermissionService(IPermissionRepository repo, IMapper mapper)
        {
            _repo = repo;
            _mapper = mapper;
        }

        public async Task<IEnumerable<PermissionDto>> GetAllAsync() => _mapper.Map<IEnumerable<PermissionDto>>(await _repo.GetAllAsync());
        public async Task<PermissionDto?> GetByIdAsync(Guid id) => _mapper.Map<PermissionDto?>(await _repo.GetByIdAsync(id));
        public async Task<PermissionDto?> GetByKeyAsync(string permissionKey)
            => _mapper.Map<PermissionDto?>(await _repo.GetByKeyAsync(permissionKey));
        public async Task CreateAsync(PermissionDto dto)
        {
            var permission = _mapper.Map<Permission>(dto);
            if (permission.Id == Guid.Empty)
            {
                permission.Id = Guid.NewGuid();
            }

            await _repo.CreateAsync(permission);
        }
        public async Task UpdateAsync(Guid id, PermissionDto dto)
        {
            var perm = _mapper.Map<Permission>(dto);
            perm.Id = id;
            await _repo.UpdateAsync(perm);
        }
        public async Task DeleteAsync(Guid id) => await _repo.DeleteAsync(id);
    }
}
