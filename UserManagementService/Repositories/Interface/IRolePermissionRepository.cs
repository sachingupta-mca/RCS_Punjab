using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface IRolePermissionRepository
    {
        Task<IEnumerable<Permission>> GetPermissionsByRoleId(Guid roleId);
        Task<IEnumerable<Permission>> GetPermissionsByUserId(Guid userId);
        Task AssignPermissionAsync(int roleId, Guid permissionId);
        Task RemovePermissionAsync(Guid roleId, Guid permissionId);
    }
}
