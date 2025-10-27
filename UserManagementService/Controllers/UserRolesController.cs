using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Security.Claims;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services;
using UserManagementService.Services.Interface;

namespace UserManagementService.Controllers
{
    [ApiController]
    [Route("api/user-roles")]
    public class UserRolesController : ControllerBase
    {
        private readonly IUserRoleService _userRoleService;
        private readonly IRoleService _roleService;
        public UserRolesController(IUserRoleService userRoleService, IRoleService roleService)
        {
            _userRoleService = userRoleService;
            _roleService = roleService;
        }

        [Authorize(Policy = AppPermissions.ManageUserRoleMapping)]
        [HttpPost]
        public async Task<IActionResult> AssignRoleToUser(Guid targetUserId, int roleId)
        {
            var actorUserId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var (actorHierarchyLevel, actorScopeLevel) = await _userRoleService.GetUserHighestRoleInfo(actorUserId);

            var targetRole = await _roleService.GetByIdAsync(roleId);
            if (targetRole == null)
                return BadRequest("Invalid role.");

            if (targetRole.HierarchyLevel <= actorHierarchyLevel)
                return Forbid("You cannot assign this role.");

            var eligibleUsers = await _userRoleService.GetUsersUnderScope(actorUserId, targetRole.ScopeLevel);
            if (!eligibleUsers.Any(u => u.Id == targetUserId))
                return Forbid("User not in your scope.");

            await _userRoleService.AssignRoleAsync(targetUserId, roleId);
            return Ok("Role assigned successfully.");
        }

        [Authorize(Policy = AppPermissions.ManageUserRoleMapping)]
        [HttpDelete]
        public async Task<IActionResult> RemoveRoleFromUser(Guid userId, int roleId)
        {
            var actorUserId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var (actorHierarchyLevel, actorScopeLevel) = await _userRoleService.GetUserHighestRoleInfo(actorUserId);

            var targetRole = await _roleService.GetByIdAsync(roleId);
            if (targetRole == null)
                return BadRequest("Invalid role.");

            if (targetRole.HierarchyLevel <= actorHierarchyLevel)
                return Forbid("You cannot remove this role for the user");

            var eligibleUsers = await _userRoleService.GetUsersUnderScope(actorUserId, targetRole.ScopeLevel);
            if (!eligibleUsers.Any(u => u.Id == userId))
                return Forbid("User not in your scope.");

            await _userRoleService.RemoveRoleAsync(userId, roleId);
            return Ok("Role Removed Successfully.");
        }

        [Authorize(Policy = AppPermissions.ViewUserRoleMapping)]
        [HttpGet("users/{userId}/roles")]
        public async Task<IActionResult> GetRolesForUser(Guid userId)
        {
            var actorUserId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var (actorHierarchyLevel, actorScopeLevel) = await _userRoleService.GetUserHighestRoleInfo(actorUserId);

            var eligibleUsers = await _userRoleService.GetUsersUnderScope(actorUserId, actorScopeLevel);
            if (!eligibleUsers.Any(u => u.Id == userId))
                return Forbid("User not in your scope.");

            var result = await _userRoleService.GetRolesForUserAsync(userId);
            return Ok(result);
        }

        [Authorize(Policy = AppPermissions.ViewUserRoleMapping)]
        [HttpGet("assignable-users/{roleId}")]
        public async Task<IActionResult> GetAssignableUsers(int roleId)
        {
            var actorUserId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var role = await _roleService.GetByIdAsync(roleId);
            if (role == null)
                return NotFound("Role not found");

            var users = await _userRoleService.GetUsersUnderScope(actorUserId, role.ScopeLevel);
            return Ok(users);
        }
    }
}