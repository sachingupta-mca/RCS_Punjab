using UserManagementService.DTOs;
using UserManagementService.ViewModels;

namespace UserManagementService.Services.Interface
{
    public interface IRolePermissionService
    {
        Task<IEnumerable<PermissionDto>> GetPermissionsForRoleAsync(int roleId);
        Task<IEnumerable<PermissionDto>> GetPermissionsForUserAsync(Guid userId);
        Task AssignPermissionAsync(int roleId, Guid permissionId);
        Task AssignPermissionsAsync(int roleId, IEnumerable<Guid> permissionIds);
        Task RemovePermissionAsync(int roleId, Guid permissionId);
        Task RemovePermissionsAsync(int roleId, IEnumerable<Guid> permissionIds);
    }
}
