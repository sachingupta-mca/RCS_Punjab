using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserManagementService.DTOs;
using UserManagementService.Services.Interface;

namespace UserManagementService.Controllers
{
    [ApiController]
    [Route("api/permissions")]
    public class PermissionController : ControllerBase
    {
        private readonly IPermissionService _service;
        public PermissionController(IPermissionService service) => _service = service;

        [Authorize(Policy = AppPermissions.ManagePermissions)]
        [HttpPost]
        public async Task<IActionResult> CreatePermission([FromBody] PermissionDto dto)
        {
            var permissionKey = dto.PermissionKey?.Trim();
            if (string.IsNullOrWhiteSpace(permissionKey))
            {
                return BadRequest("Permission key is required.");
            }

            dto.PermissionKey = permissionKey;

            var existing = await _service.GetByKeyAsync(permissionKey);
            if (existing != null)
            {
                return Conflict($"Permission with key '{permissionKey}' already exists.");
            }

            await _service.CreateAsync(dto);
            return Ok("Permission created successfully.");
        }

        // [Authorize(Policy = AppPermissions.ViewPermissions)]
        [HttpGet]
        public async Task<IActionResult> GetAllPermissions()
        {
            var permissions = await _service.GetAllAsync();
            return Ok(permissions);
        }

        [Authorize(Policy = AppPermissions.ViewPermissions)]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetPermission(Guid id)
        {
            var permission = await _service.GetByIdAsync(id);
            if (permission == null)
            {
                return NotFound($"Permission with id '{id}' not found.");
            }

            return Ok(permission);
        }

        [Authorize(Policy = AppPermissions.ManagePermissions)]
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> UpdatePermission(Guid id, [FromBody] PermissionDto dto)
        {
            var existing = await _service.GetByIdAsync(id);
            if (existing == null)
            {
                return NotFound($"Permission with id '{id}' not found.");
            }

            var permissionKey = dto.PermissionKey?.Trim();
            if (string.IsNullOrWhiteSpace(permissionKey))
            {
                return BadRequest("Permission key is required.");
            }

            dto.PermissionKey = permissionKey;

            var duplicate = await _service.GetByKeyAsync(permissionKey);
            if (duplicate != null && duplicate.Id != id)
            {
                return Conflict($"Permission with key '{permissionKey}' already exists.");
            }

            await _service.UpdateAsync(id, dto);
            return Ok("Permission updated successfully.");
        }

        [Authorize(Policy = AppPermissions.ManagePermissions)]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeletePermission(Guid id)
        {
            var existing = await _service.GetByIdAsync(id);
            if (existing == null)
            {
                return NotFound($"Permission with id '{id}' not found.");
            }

            await _service.DeleteAsync(id);
            return Ok("Permission deleted successfully.");
        }
    }
}
