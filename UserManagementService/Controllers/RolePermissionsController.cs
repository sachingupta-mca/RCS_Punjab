using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Linq;
using System.Security.Claims;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services;
using UserManagementService.Services.Interface;

namespace UserManagementService.Controllers
{
    [ApiController]
    [Route("api/role-permissions")]
    public class RolePermissionsController : ControllerBase
    {
        private readonly IRolePermissionService _rolePermissionService;
        private readonly IRoleService _roleService;

        public RolePermissionsController(IRolePermissionService rolePermissionService, IRoleService roleService)
        {
            _rolePermissionService = rolePermissionService;
            _roleService = roleService;
        }
        
        [Authorize(Policy = AppPermissions.RolePermissionAssign)]
        [HttpPost]
        public async Task<IActionResult> AssignPermissionToRole(int roleId, Guid permissionId)
        {
            await _rolePermissionService.AssignPermissionAsync(roleId, permissionId);
            return Ok("Permission assigned to Role successfully.");
        }

        [Authorize(Policy = AppPermissions.RolePermissionAssignBulk)]
        [HttpPost("bulk")]
        public async Task<IActionResult> AssignPermissionsToRole([FromBody] RolePermissionBulkAssignDto request)
        {
            if (request == null)
            {
                return BadRequest("Request body is required.");
            }
            if (request.PermissionIds == null || !request.PermissionIds.Any())
            {
                return BadRequest("At least one permission ID is required.");
            }

            await _rolePermissionService.AssignPermissionsAsync(request.RoleId, request.PermissionIds);
            return Ok();
        }

        [Authorize(Policy = AppPermissions.RolePermissionRemove)] 
        [HttpDelete]
        public async Task<IActionResult> RemovePermissionFromRole(int roleId, Guid permissionId)
        {
            await _rolePermissionService.RemovePermissionAsync(roleId, permissionId);
            return Ok();
        }

        [Authorize(Policy = AppPermissions.RolePermissionRemoveBulk)]
        [HttpDelete("bulk")]
        public async Task<IActionResult> RemovePermissionsFromRole([FromBody] RolePermissionBulkRemoveDto request)
        {
            if (request == null)
            {
                return BadRequest("Request body is required.");
            }
            if (request.PermissionIds == null || !request.PermissionIds.Any())
            {
                return BadRequest("At least one permission ID is required.");
            }

            await _rolePermissionService.RemovePermissionsAsync(request.RoleId, request.PermissionIds);
            return Ok();
        }

        [Authorize(Policy = AppPermissions.RolePermissionViewForRole)]
        [HttpGet("roles/{roleId}/permissions")]
        public async Task<IActionResult> GetPermissionsForRole(int roleId)
        {
            var result = await _rolePermissionService.GetPermissionsForRoleAsync(roleId);
            return Ok(result);
        }
        
        [Authorize(Policy = AppPermissions.RolePermissionViewForUser)]
        [HttpGet("users/{userId}/permissions")]
        public async Task<IActionResult> GetPermissionsForUser(Guid userId)
        {
            var result = await _rolePermissionService.GetPermissionsForUserAsync(userId);
            return Ok(result);
        }

        [Authorize]
        [HttpGet("users/{userId}/permissions/{permissionKey}/check")]
        public async Task<IActionResult> CheckPermission(Guid userId, string permissionKey)
        {
            var callerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (callerIdClaim == null || !Guid.TryParse(callerIdClaim, out var callerId) || callerId != userId)
            {
                return Forbid();
            }

            var hasPermission = await _roleService.UserHasPermission(userId, permissionKey);
            return Ok(new PermissionCheckResponse(hasPermission));
        }

        private sealed record PermissionCheckResponse(bool HasPermission);
    }
}
