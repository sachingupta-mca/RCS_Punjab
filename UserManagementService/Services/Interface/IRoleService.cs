using UserManagementService.DTOs;
using UserManagementService.ViewModels;

namespace UserManagementService.Services.Interface
{
    public interface IRoleService
    {
        Task<IEnumerable<RoleDto>> GetAllAsync();
        Task<RoleDto?> GetByIdAsync(int id);
        Task<RoleDto?> CheckBeforeCreateAsync(string roleName);
        Task<RoleDto?> GetByKeyAsync(string roleKey);
        Task CreateAsync(RoleDto dto);
        Task UpdateAsync(int id, RoleDto dto);
        Task DeleteAsync(int id);
        Task<bool> UserHasPermission(Guid userId, string permissionKey);
    }
}
