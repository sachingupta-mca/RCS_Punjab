using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Linq;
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
        public RolePermissionsController(IRolePermissionService rolePermissionService)
        {
            _rolePermissionService = rolePermissionService;
        }
        
        [Authorize(Policy = AppPermissions.UserManagementAssignToRolePermissions)]
        [HttpPost]
        public async Task<IActionResult> AssignPermissionToRole(int roleId, Guid permissionId)
        {
            await _rolePermissionService.AssignPermissionAsync(roleId, permissionId);
            return Ok("Permission assigned to Role successfully.");
        }
        
        [Authorize(Policy = AppPermissions.UserManagementAssignBulkPermissions)]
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

        [Authorize(Policy = AppPermissions.UserManagementDeletePermissions)]
        [HttpDelete]
        public async Task<IActionResult> RemovePermissionFromRole(int roleId, Guid permissionId)
        {
            await _rolePermissionService.RemovePermissionAsync(roleId, permissionId);
            return Ok();
        }

        [Authorize(Policy = AppPermissions.UserManagementRemoveBulkPermissions)]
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

        [Authorize(Policy = AppPermissions.UserManagementViewRolePermissions)]
        [HttpGet("roles/{roleId}/permissions")]
        public async Task<IActionResult> GetPermissionsForRole(int roleId)
        {
            var result = await _rolePermissionService.GetPermissionsForRoleAsync(roleId);
            return Ok(result);
        }
        
        [Authorize(Policy = AppPermissions.UserManagementViewUserPermissions)]
        [HttpGet("users/{userId}/permissions")]
        public async Task<IActionResult> GetPermissionsForUser(Guid userId)
        {
            var result = await _rolePermissionService.GetPermissionsForUserAsync(userId);
            return Ok(result);
        }
    }
}
