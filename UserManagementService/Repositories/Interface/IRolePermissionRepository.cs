using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface IRolePermissionRepository
    {
        Task<IEnumerable<Permission>> GetPermissionsByRoleId(int roleId);
        Task<IEnumerable<Permission>> GetPermissionsByUserId(Guid userId);
        Task AssignPermissionAsync(int roleId, Guid permissionId);
        Task RemovePermissionAsync(int roleId, Guid permissionId);
    }
}
