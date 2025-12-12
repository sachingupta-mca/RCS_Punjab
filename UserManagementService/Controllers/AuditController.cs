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
    // [Authorize(Policy = AppPermissions.ViewAuditLogs)]
    [ApiController]
    [Route("api/audit")]
    public class AuditController : ControllerBase
    {
        private readonly IAuditService _auditService;

        public AuditController(IAuditService auditService) => _auditService = auditService;

        // [Authorize(Policy = AppPermissions.AuditViewDbLogs)]
        [HttpGet("db")]
        public async Task<IActionResult> GetAuditLogs(string? table = null, Guid? userId = null)
        {
            var logs = await _auditService.GetDbLogsAsync(table, userId);
            return Ok(logs);
        }

        // [Authorize(Policy = AppPermissions.AuditViewLogFiles)]
        [HttpGet("files")]
        public async Task<IActionResult> ListLogFiles()
        {
            var files = await _auditService.ListLogFilesAsync();
            return Ok(files);
        }

        // [Authorize(Policy = AppPermissions.AuditViewLogFileContent)]
        [HttpGet("files/view")]
        public IActionResult ViewFile([FromQuery] string relativePath)
        {
            var filePath = Path.Combine("logs", "audit", relativePath);
            if (!System.IO.File.Exists(filePath)) return NotFound("File not found");
            var content = System.IO.File.ReadAllText(filePath);
            return Content(content, "application/json");
        }
    }
}
