using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface IRoleRepository
    {
        Task<IEnumerable<Role>> GetAllAsync();
        Task<Role?> GetByIdAsync(int id);
        Task<Role?> CheckBeforeCreateAsync(string roleName);
        Task<Role?> GetByKeyAsync(string roleKey);
        Task CreateAsync(Role role);
        Task UpdateAsync(Role role);
        Task DeleteAsync(int id);
        Task<bool> UserHasPermission(Guid userId, string permissionKey);
    }
}
