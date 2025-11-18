using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface IRolePermissionRepository
    {
        Task<IEnumerable<Permission>> GetPermissionsByRoleId(int roleId);
        Task<IEnumerable<Permission>> GetPermissionsByUserId(Guid userId);
        Task AssignPermissionAsync(int roleId, Guid permissionId);
        Task AssignPermissionsAsync(int roleId, IEnumerable<Guid> permissionIds);
        Task RemovePermissionAsync(int roleId, Guid permissionId);
        Task RemovePermissionsAsync(int roleId, IEnumerable<Guid> permissionIds);
    }
}
