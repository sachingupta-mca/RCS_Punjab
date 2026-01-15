using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface IUserRoleRepository
    {
        Task AssignRoleAsync(Guid userId, int roleId);
        Task RemoveRoleAsync(Guid userId, int roleId);
        Task<IEnumerable<Role>> GetRolesByUserId(Guid userId);
        Task<(int HierarchyLevel, string ScopeLevel)> GetUserHighestRoleInfo(Guid userId);
        Task<IEnumerable<User>> GetUsersUnderScope(Guid actorUserId, string scopeLevel);
        Task<(IEnumerable<User> Items, int TotalCount)> GetUsersUnderScopePaged(
            Guid actorUserId,
            string scopeLevel,
            int page,
            int pageSize,
            string? search,
            bool? isActive
        );

    }
}
