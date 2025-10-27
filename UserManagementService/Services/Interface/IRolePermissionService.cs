using UserManagementService.DTOs;
using UserManagementService.ViewModels;

namespace UserManagementService.Services.Interface
{
    public interface IRolePermissionService
    {
        Task<IEnumerable<PermissionDto>> GetPermissionsForRoleAsync(Guid roleId);
        Task<IEnumerable<PermissionDto>> GetPermissionsForUserAsync(Guid userId);
        Task AssignPermissionAsync(int roleId, Guid permissionId);
        Task RemovePermissionAsync(Guid roleId, Guid permissionId);
    }
}
