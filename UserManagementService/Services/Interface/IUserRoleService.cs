using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.ViewModels;

namespace UserManagementService.Services.Interface
{
    public interface IUserRoleService
    {
        Task AssignRoleAsync(Guid userId, int roleId);
        Task RemoveRoleAsync(Guid userId, int roleId);
        Task<IEnumerable<RoleDto>> GetRolesForUserAsync(Guid userId);
        Task<(int HierarchyLevel, string ScopeLevel)> GetUserHighestRoleInfo(Guid userId);
        Task<IEnumerable<UserViewModel>> GetUsersUnderScope(Guid actorUserId, string scopeLevel);
        Task<PagedResult<UserViewModel>> GetUsersUnderScopePaged(
            Guid actorUserId,
            string scopeLevel,
            int page,
            int pageSize,
            string? search,
            bool? isActive
        );

    }
}
