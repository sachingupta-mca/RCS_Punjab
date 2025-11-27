using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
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
        private readonly ITokenService _tokenService;
        private readonly ILoginSessionService _loginSessionService;
        private readonly ISessionEventService _sessionEventService;
        private readonly IRoleService _roleService;
        public UserRolesController(IUserRoleService userRoleService, ITokenService tokenService,
            ILoginSessionService loginSessionService, ISessionEventService sessionEventService, IRoleService roleService)
        {
            _userRoleService = userRoleService;
            _tokenService = tokenService;
            _loginSessionService = loginSessionService;
            _sessionEventService = sessionEventService;
            _roleService = roleService;
        }

        [Authorize(Policy = AppPermissions.UserManagementManageUserRoleMapping)]
        [HttpPost]
        public async Task<IActionResult> AssignRoleToUser(Guid targetUserId, int roleId)
        {
            // var actorUserId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            if (!TryGetTokenContext(out var userId, out var jti))
            {
                return Unauthorized("Unable to resolve the current user.");
            }
            var callerId = ResolveCallerId(userId);
             // 1. Revoke refresh token (prefer the matching jti, fall back to all)
            if (jti.HasValue && callerId == userId)
                await _tokenService.InvalidateByUserAndJtiAsync(userId, jti.Value);
            else
                await _tokenService.InvalidateAllForUserAsync(userId);

            var actorUserId = callerId;
            var (actorHierarchyLevel, actorScopeLevel) = await _userRoleService.GetUserHighestRoleInfo(actorUserId);

            var targetRole = await _roleService.GetByIdAsync(roleId);
            if (targetRole == null)
                return BadRequest("Invalid role.");

            if(actorHierarchyLevel != 1)
            {
                if (targetRole.HierarchyLevel <= actorHierarchyLevel)
                return StatusCode(StatusCodes.Status403Forbidden, "You cannot assign this role.");
                var eligibleUsers = await _userRoleService.GetUsersUnderScope(actorUserId, targetRole.ScopeLevel);
                if (!eligibleUsers.Any(u => u.Id == targetUserId))
                    return StatusCode(StatusCodes.Status403Forbidden, "User not in your scope.333");
            }

            await _userRoleService.AssignRoleAsync(targetUserId, roleId);
            return Ok("Role assigned successfully.");
        }

        [Authorize(Policy = AppPermissions.UserManagementManageUserRoleMapping)]
        [HttpDelete]
        public async Task<IActionResult> RemoveRoleFromUser(Guid targetUserId, int roleId)
        {
            if (!TryGetTokenContext(out var userId, out var jti))
            {
                return Unauthorized("Unable to resolve the current user.");
            }
            var callerId = ResolveCallerId(userId);
             // 1. Revoke refresh token (prefer the matching jti, fall back to all)
            if (jti.HasValue && callerId == userId)
                await _tokenService.InvalidateByUserAndJtiAsync(userId, jti.Value);
            else
                await _tokenService.InvalidateAllForUserAsync(userId);

            var actorUserId = callerId;
            var (actorHierarchyLevel, actorScopeLevel) = await _userRoleService.GetUserHighestRoleInfo(actorUserId);

            var targetRole = await _roleService.GetByIdAsync(roleId);
            if (targetRole == null)
                return BadRequest("Invalid role.");
            if(actorHierarchyLevel != 1)
            {
                if (targetRole.HierarchyLevel <= actorHierarchyLevel)
                    return StatusCode(StatusCodes.Status403Forbidden, "You cannot remove this role for the user");

                var eligibleUsers = await _userRoleService.GetUsersUnderScope(actorUserId, targetRole.ScopeLevel);
                if (!eligibleUsers.Any(u => u.Id == targetUserId))
                    return StatusCode(StatusCodes.Status403Forbidden, "User not in your scope.222");
            }

            await _userRoleService.RemoveRoleAsync(targetUserId, roleId);
            return Ok("Role Removed Successfully.");
        }

        [Authorize]
        [HttpGet("users/{userId}/roles")]
        public async Task<IActionResult> GetRolesForUser(Guid userId)
        {
            if (!TryGetTokenContext(out var actorUserId, out _))
            {
                return Unauthorized("Unable to resolve the current user.");
            }

            if (actorUserId != userId)
            {
                var (actorHierarchyLevel, actorScopeLevel) = await _userRoleService.GetUserHighestRoleInfo(actorUserId);
                if(actorHierarchyLevel != 1)
                {   
                    if (string.IsNullOrWhiteSpace(actorScopeLevel))
                        return StatusCode(StatusCodes.Status403Forbidden, "User scope is not configured for the current user.");

                    var eligibleUsers = await _userRoleService.GetUsersUnderScope(actorUserId, actorScopeLevel);
                    if (!eligibleUsers.Any(u => u.Id == userId))
                        return StatusCode(StatusCodes.Status403Forbidden, "User not in your scope.111");
                }
            }

            var result = await _userRoleService.GetRolesForUserAsync(userId);
            return Ok(result);
        }

        [Authorize(Policy = AppPermissions.UserManagementViewUserRoleMapping)]
        [HttpGet("assignable-users/{roleId}")]
        public async Task<IActionResult> GetAssignableUsers(int roleId)
        {
            // var actorUserId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            if (!TryGetTokenContext(out var userId, out var jti))
            {
                return Unauthorized("Unable to resolve the current user.");
            }
            var actorUserId = userId;
            var role = await _roleService.GetByIdAsync(roleId);
            if (role == null)
                return NotFound("Role not found");

            var users = await _userRoleService.GetUsersUnderScope(actorUserId, role.ScopeLevel);
            return Ok(users);
        }
        private bool TryGetTokenContext(out Guid userId, out Guid? jti)
        {
            if (TryResolveFromPrincipal(User, out userId, out jti))
            {
                return true;
            }

            var bearerToken = ExtractBearerToken(Request.Headers["Authorization"]);
            if (string.IsNullOrWhiteSpace(bearerToken))
            {
                userId = Guid.Empty;
                jti = null;
                return false;
            }

            return TryResolveFromTokenString(bearerToken, out userId, out jti);
        }

        private Guid ResolveCallerId(Guid fallbackUserId)
        {
            var callerClaim = User.FindFirst(ClaimTypes.Actor)?.Value
                              ?? User.FindFirst("caller_id")?.Value;

            return Guid.TryParse(callerClaim, out var callerId) && callerId != Guid.Empty
                ? callerId
                : fallbackUserId;
        }

        private static bool TryResolveFromPrincipal(ClaimsPrincipal? principal, out Guid userId, out Guid? jti)
        {
            userId = Guid.Empty;
            jti = null;

            if (principal == null || principal.Identity?.IsAuthenticated != true)
            {
                return false;
            }

            var idClaim = principal.FindFirst(ClaimTypes.NameIdentifier) ?? principal.FindFirst(JwtRegisteredClaimNames.Sub);
            if (idClaim == null || !Guid.TryParse(idClaim.Value, out userId))
            {
                return false;
            }

            var jtiClaim = principal.FindFirst(JwtRegisteredClaimNames.Jti);
            if (jtiClaim != null && Guid.TryParse(jtiClaim.Value, out var parsedJti))
            {
                jti = parsedJti;
            }

            return true;
        }

        private static string? ExtractBearerToken(string? authorizationHeader)
        {
            if (string.IsNullOrWhiteSpace(authorizationHeader))
            {
                return null;
            }

            const string prefix = "Bearer ";
            return authorizationHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? authorizationHeader.Substring(prefix.Length).Trim()
                : authorizationHeader.Trim();
        }

        private static bool TryResolveFromTokenString(string token, out Guid userId, out Guid? jti)
        {
            userId = Guid.Empty;
            jti = null;

            try
            {
                var handler = new JwtSecurityTokenHandler();
                var jwt = handler.ReadJwtToken(token);

                var idClaim = jwt.Claims.FirstOrDefault(c =>
                    string.Equals(c.Type, ClaimTypes.NameIdentifier, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(c.Type, JwtRegisteredClaimNames.Sub, StringComparison.OrdinalIgnoreCase));

                if (idClaim == null || !Guid.TryParse(idClaim.Value, out userId))
                {
                    return false;
                }

                var jtiClaim = jwt.Claims.FirstOrDefault(c =>
                    string.Equals(c.Type, JwtRegisteredClaimNames.Jti, StringComparison.OrdinalIgnoreCase));

                if (jtiClaim != null && Guid.TryParse(jtiClaim.Value, out var parsedJti))
                {
                    jti = parsedJti;
                }

                return true;
            }
            catch
            {
                userId = Guid.Empty;
                jti = null;
                return false;
            }
        }
    }
}
