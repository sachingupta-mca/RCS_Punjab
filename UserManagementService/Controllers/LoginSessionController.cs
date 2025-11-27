using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services.Interface;

namespace UserManagementService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LoginSessionController : ControllerBase
    {
        private readonly ILoginSessionRepository _sessionRepo;
        private readonly ISessionEventRepository _eventRepo;

        public LoginSessionController(ILoginSessionRepository sessionRepo, ISessionEventRepository eventRepo)
        {
            _sessionRepo = sessionRepo;
            _eventRepo = eventRepo;
        }

        [Authorize]
        [HttpGet("active")]
        public async Task<IActionResult> GetActiveSession()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            // var userIdStr = "0c9e64ca-ea0f-402c-8c18-6bb0ce2c4f27".ToString();
            if (!Guid.TryParse(userIdStr, out var userId))
                return Unauthorized();

            var session = await _sessionRepo.GetActiveSessionByUserAsync(userId);
            if (session == null) return NotFound("No active session");

            return Ok(session);
        }

        [Authorize]
        [HttpPost("create")]
        public async Task<IActionResult> CreateSession([FromBody] CreateSessionDto dto)
        {
            var sessionId = await _sessionRepo.CreateAsync(dto);
            await _eventRepo.LogEventAsync(new SessionEventDto
            {
                EventType = "login",
                ActorUserId = dto.UserId,
                TargetUserId = dto.UserId,
                Target = dto.Target,
                IpAddress = dto.IpAddress,
                Reason = "Login success"
            });

            return Ok(new { SessionId = sessionId });
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdStr, out var userId))
                return Unauthorized();

            await _sessionRepo.EndActiveSessionAsync(userId);

            await _eventRepo.LogEventAsync(new SessionEventDto
            {
                EventType = "logout",
                ActorUserId = userId,
                TargetUserId = userId,
                Target = "default", // optional
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                Reason = "User logout"
            });

            return Ok("Logout successful.");
        }

        [Authorize(Policy = AppPermissions.UserManagementManageSessions)]
        [HttpPost("terminate")]
        public async Task<IActionResult> ForceLogout([FromBody] Guid targetUserId)
        {
            await _sessionRepo.EndActiveSessionAsync(targetUserId);

            await _eventRepo.LogEventAsync(new SessionEventDto
            {
                EventType = "force_logout",
                ActorUserId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value),
                TargetUserId = targetUserId,
                Target = "admin",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                Reason = "Force logout by admin"
            });

            return Ok("User forcibly logged out.");
        }
    }
}