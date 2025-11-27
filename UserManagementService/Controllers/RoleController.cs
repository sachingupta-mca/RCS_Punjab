using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services.Interface;

namespace UserManagementService.Controllers
{
    [ApiController]
    [Route("api/roles")]
    public class RoleController : ControllerBase
    {
        private readonly IRoleService _service;
        public RoleController(IRoleService service) => _service = service;

        [Authorize(Policy = AppPermissions.UserManagementManageRoles)]
        [HttpPost]
        public async Task<IActionResult> CreateRole([FromBody] RoleDto dto)
        {
            var existing = await _service.CheckBeforeCreateAsync(dto.RoleName);
            if (existing != null)
            {
                return BadRequest($"Role with name '{dto.RoleName}' already exists.");
            }
            await _service.CreateAsync(dto);
            return Ok("Role created successfully.");
        }

        // [Authorize(Policy = AppPermissions.UserManagementViewRoles)]
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetAllRoles()
        {
           var getAllRoles = await _service.GetAllAsync();
            return Ok(getAllRoles);
        }

        [Authorize(Policy = AppPermissions.UserManagementViewRoles)]
        [HttpGet]
        [Route("{id}")]
        public async Task<IActionResult> GetRole(int id)
        {
            var role = await _service.GetByIdAsync(id);

            if (role == null)
            {
                return NotFound($"Role with id '{id}' not found.");
            }

            return Ok(role);
        }

        [Authorize(Policy = AppPermissions.UserManagementManageRoles)]
        [HttpPut]
        [Route("{id}")]
        public async Task<IActionResult> UpdateRole(int id, RoleDto dto)
        {
            var role = await _service.GetByIdAsync(id);

            if (role == null)
            {
                return NotFound($"Role with id '{id}' not found.");
            }
            else
            {
                await _service.UpdateAsync(id, dto);
                return Ok("Role updated successfully.");
            }
        }

        [Authorize(Policy = AppPermissions.UserManagementManageRoles)]
        [HttpDelete]
        [Route("{id}")]
        public async Task<IActionResult> DeleteRole(int id)
        {
            var role = await _service.GetByIdAsync(id);

            if (role == null)
            {
                return NotFound($"Role with id '{id}' not found.");
            }
            else
            {
                await _service.DeleteAsync(id);
                return Ok("Role Deleted successfully.");
            }
        }
    }
}