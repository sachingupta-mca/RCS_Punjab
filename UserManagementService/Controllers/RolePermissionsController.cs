using Microsoft.AspNetCore.Mvc;
using System.Data;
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
        
        [HttpPost]
        public async Task<IActionResult> AssignPermissionToRole(int roleId, Guid permissionId)
        {
            await _rolePermissionService.AssignPermissionAsync(roleId, permissionId);
            return Ok();
        }

        [HttpDelete]
        public async Task<IActionResult> RemovePermissionFromRole(int roleId, Guid permissionId)
        {
            await _rolePermissionService.RemovePermissionAsync(roleId, permissionId);
            return Ok();
        }

        [HttpGet("roles/{roleId}/permissions")]
        public async Task<IActionResult> GetPermissionsForRole(int roleId)
        {
            var result = await _rolePermissionService.GetPermissionsForRoleAsync(roleId);
            return Ok(result);
        }
        
        [HttpGet("users/{userId}/permissions")]
        public async Task<IActionResult> GetPermissionsForUser(Guid userId)
        {
            var result = await _rolePermissionService.GetPermissionsForUserAsync(userId);
            return Ok(result);
        }
    }
}