using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections;
using System.Security.Claims;
using UserManagementService.DTOs;
using UserManagementService.DTOs.User;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services.Interface;
using UserManagementService.Enums;

//[Route("api/[controller]")] for Internal user creation like OFFICER, ADMIN, SUPERADMIN, JR, DR, AR, Dealing Hand, etc. User
namespace UserManagementService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IUserRoleService _userRoleService;
        private readonly ILoginSessionService _loginSessionService;
        private readonly ISessionEventService _sessionEventService;
        private readonly IPasswordService _passwordService;
        private readonly IRoleService _roleService;
        private readonly ILocationService _locationService;
        private const int MaxPageSize = 100;

        public UserController(
            IUserService userService, 
            IUserRoleService userRoleService, 
            ILoginSessionService loginSessionService,
            ISessionEventService sessionEventService, 
            IPasswordService passwordService,
            IRoleService roleService,
            ILocationService locationService)
        {
            _userService = userService;
            _userRoleService = userRoleService;
            _sessionEventService = sessionEventService;
            _loginSessionService = loginSessionService;
            _passwordService = passwordService;
            _roleService = roleService;
            _locationService = locationService;
        }

        [Authorize(Policy = AppPermissions.UserViewByMobile)]
        [HttpGet("mobile/{mobile}")]
        public async Task<IActionResult> GetByMobile(string mobile, string channel)
        {
            var result = await _userService.GetUserByChannelAsync(mobile, channel);
            return result == null ? NotFound() : Ok(result);
        }

        [Authorize(Policy = AppPermissions.UserViewByEmail)]
        [HttpGet("email/{email}")]
        public async Task<IActionResult> GetByEmail(string email, string channel)
        {
            var result = await _userService.GetUserByChannelAsync(email, channel);
            return result == null ? NotFound() : Ok(result);
        }

        [Authorize(Policy = AppPermissions.UserViewUnderScope)]
        [HttpGet("GetAllUsersUnderMe")]
        public async Task<IActionResult> GetAllUsersUnderMe()
        {
            var actorUserId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            // var actorUserId = 'Guid.Parse("699c12af-b5b1-4f30-adf0-2dd0a32e67d0")';
            var (actorHierarchyLevel, actorScopeLevel) = await _userRoleService.GetUserHighestRoleInfo(actorUserId);

            var usersResult = await _userRoleService.GetUsersUnderScope(actorUserId, actorScopeLevel);

            if (usersResult == null || !usersResult.Any())
                return NotFound();

            return Ok(usersResult);
        }

        [Authorize(Policy = AppPermissions.UserViewUnderScope)]
        [HttpGet("GetAllUsersUnderMePaged")]
        public async Task<IActionResult> GetAllUsersUnderMePaged(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] string? status = null)
        {
            page = NormalizePage(page);
            pageSize = NormalizePageSize(pageSize);
            var isActive = ParseStatus(status);

            var actorUserId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var (_, actorScopeLevel) = await _userRoleService.GetUserHighestRoleInfo(actorUserId);
            var usersResult = await _userRoleService.GetUsersUnderScopePaged(
                actorUserId,
                actorScopeLevel,
                page,
                pageSize,
                search,
                isActive
            );

            return Ok(usersResult);
        }

        [Authorize(Policy = AppPermissions.UserViewUnderScopeById)]
        [HttpGet("GetUserUnderMeById/{userId}")]
        public async Task<IActionResult> GetUserUnderMeById(Guid userId)
        {
            var actorUserId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var (actorHierarchyLevel, actorScopeLevel) = await _userRoleService.GetUserHighestRoleInfo(actorUserId);

            var usersResult = await _userRoleService.GetUsersUnderScope(actorUserId, actorScopeLevel);

            if (usersResult == null || !usersResult.Any(u => u.Id == userId))
                return NotFound();

            return Ok(usersResult.Single(x => x.Id == userId));
        }

        [Authorize(Policy = AppPermissions.UserViewUnderScopeByName)]
        [HttpGet("GetUserUnderMeByName/{userName}")]
        public async Task<IActionResult> GetUserUnderMeByName(string userName)
        {
            var actorUserId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var (actorHierarchyLevel, actorScopeLevel) = await _userRoleService.GetUserHighestRoleInfo(actorUserId);

            var usersResult = await _userRoleService.GetUsersUnderScope(actorUserId, actorScopeLevel);

            if (usersResult == null || !usersResult.Any(x => x.Name == userName))
                return NotFound();

            return Ok(usersResult.Where(x => x.Name == userName));
        }

        [Authorize(Policy = AppPermissions.UserViewAll)]
        [HttpGet("GetAllUsers")]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _userService.GetAllUserAsync();

            if (users == null || !users.Any())
                return NotFound();

            return Ok(users);
        }

        [Authorize(Policy = AppPermissions.UserViewAll)]
        [HttpGet("GetAllUsersPaged")]
        public async Task<IActionResult> GetAllUsersPaged(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] string? status = null)
        {
            page = NormalizePage(page);
            pageSize = NormalizePageSize(pageSize);
            var isActive = ParseStatus(status);

            var users = await _userService.GetAllUserPagedAsync(
                page,
                pageSize,
                search,
                isActive
            );

            return Ok(users);
        }

        [Authorize(Policy = AppPermissions.UserViewById)]
        [HttpGet("GetUserById/{userId}")]
        public async Task<IActionResult> GetUserById(Guid userId)
        {
            
            var usersResult = await _userService.GetUserByIdAsync(userId);

            if (usersResult == null)
                return NotFound();

            return Ok(usersResult);
        }

        private static int NormalizePage(int page)
            => page < 1 ? 1 : page;

        private static int NormalizePageSize(int pageSize)
            => Math.Min(Math.Max(pageSize, 1), MaxPageSize);

        private static bool? ParseStatus(string? status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return null;

            var normalized = status.Trim().ToLowerInvariant();
            return normalized switch
            {
                "active" => true,
                "inactive" => false,
                "all" => null,
                _ => null
            };
        }

        [Authorize(Policy = AppPermissions.UserViewByName)]
        [HttpGet("GetUserByName/{userName}")]
        public async Task<IActionResult> GetUserByName(string userName)
        {
            var usersResult = await _userService.GetUserByNameAsync(userName);

            if (usersResult == null)
                return NotFound();

            return Ok(usersResult);
        }

        [Authorize(Policy = AppPermissions.UserCreate)]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterOfficerDto model)
        {
            var normalizedChannel = model.MobileNumber != null ? OtpChannel.mobile.ToString() : OtpChannel.email.ToString();
            
            try
            {
                await _userService.ValidatePasswordAsync(model.Password, model.ConfirmPassword);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }

            // Verify role exists before creating user
            var role = await _roleService.GetByKeyAsync(model.RoleKey);
            if (role == null || !int.TryParse(role.Id, out var roleId))
            {
                return BadRequest($"Invalid RoleKey '{model.RoleKey}'.");
            }

            var target = !string.IsNullOrWhiteSpace(model.MobileNumber) ? model.MobileNumber : model.Email;
            
            if (string.IsNullOrWhiteSpace(target))
            {
                return BadRequest("Mobile number or Email is required.");
            }

            var existingUser = await _userService.GetUserByChannelAsync(target, normalizedChannel);
            if (existingUser != null)
            {
                return BadRequest($"User already exists with this {normalizedChannel}.");
            }

            var newUser = new UserDto
            {
                Name = model.Name,
                Mobile = model.MobileNumber,
                Email = model.Email,
                Country = "India",
                State = "Punjab",
                District = "", // Stored via SaveUserAssignmentsAsync instead
                Block = "",    // Stored via SaveUserAssignmentsAsync instead
                Password = _passwordService.Hash(model.Password),
                ConfirmPassword = string.Empty,
            };

            var createdUser = await _userService.RegisterAsync(newUser);
            
            if (createdUser == null)
            {
                return StatusCode(500, "Failed to create user");
            }

            // 1. Assign Role
            await _userRoleService.AssignRoleAsync(createdUser.Id, roleId);

            // 2. Assign Locations
            var locationRequest = new UserLocationAssignmentRequest
            {
                StateCodes = model.StateCodes ?? "",
                DivisionCodes = model.DivisionCodes ?? "",
                DistrictCodes = model.DistrictCodes ?? "",
                BlockCodes = model.BlockCodes ?? "",
                CircleCodes = model.CircleCodes ?? ""
            };
            
            await _locationService.SaveUserAssignmentsAsync(createdUser.Id, locationRequest);

            return Ok(new { message = "User Registered Successfully", user = createdUser, roleAssigned = role.RoleName });
        }

        [Authorize(Policy = AppPermissions.UserResetPassword)]
        [HttpPut("password-reset/{userId}")]
        public async Task<IActionResult> PasswordReset(Guid userId, [FromBody] PasswordResetOfficerDto model)
        {
            var user = await _userService.GetUserEntityByIdAsync(userId);

            if (user == null)
            {
                return BadRequest("User Does Not Exists");
            }

            var loginTarget = user.Mobile ?? user.Email ?? "unknown";

            try
            {
                await _userService.ValidatePasswordAsync(model.Password, model.ConfirmPassword);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            
            var hashedPassword = _passwordService.Hash(model.Password);
            await _userService.UpdatePasswordAsync(user.Id, hashedPassword);
            await _loginSessionService.EndActiveSessionAsync(user.Id);

            await _sessionEventService.LogEventAsync(new SessionEventDto
            {
                EventType = "password_reset",
                ActorUserId = user.Id,
                TargetUserId = user.Id,
                Target = loginTarget,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                Reason = "Password reset via authenticated session"
            });

            return Ok(new { message = "Password reset successfully" });
        }

        [Authorize(Policy = AppPermissions.UserUpdate)]
        [HttpPut("Update/{userId}")]
        public async Task<IActionResult> UpdateUser(Guid userId, [FromBody] UserUpdateByOfficerDto model)
        {
            var usersResult = await _userService.GetUserByIdAsync(userId);

            if (usersResult != null)
            {
                var newUser = new UserDto
                {
                    Name = model.Name,
                    Country = "India",
                    State = "Punjab",
                    District = model.District,
                    Block = model.Block,

                };
                newUser.ConfirmPassword = string.Empty;

                usersResult = await _userService.UpdateAsync(userId, newUser);

                return Ok(new { message = "User Update Successfully", usersResult });
            }
            else
            {
                return BadRequest("User Does Not Exists");
            }
        }

        [Authorize(Policy = AppPermissions.UserDeactivate)]
        [HttpPut("deactivate/{userId}")]
        public async Task<IActionResult> DeactivateUser(Guid userId)
        {
            var user = await _userService.GetUserByIdAsync(userId);

            if (user == null)
            {
                return BadRequest("User Does Not Exists");
            }

            try
            {
                await _userService.DeactivateAsync(userId);
            }
            catch (KeyNotFoundException)
            {
                return BadRequest("User Does Not Exists");
            }

            return Ok(new { message = "User Deactivate Successfully", user });
        }

        [Authorize(Policy = AppPermissions.UserActivate)]
        [HttpPut("Activate/{userId}")]
        public async Task<IActionResult> ActiveUser(Guid userId)
        {
            var user = await _userService.GetDeactivateUserByIdAsync(userId);

            if (user == null)
            {
                return BadRequest("User Does Not Exists");
            }

            try
            {
                await _userService.ActivateAsync(userId);
            }
            catch (KeyNotFoundException)
            {
                return BadRequest("User Does Not Exists");
            }

            return Ok(new { message = "User Activate Successfully", user });
        }

        [Authorize(Policy = AppPermissions.UserDelete)]
        [HttpDelete]
        [Route("{userId}")]
        public async Task<IActionResult> DeleteUser(Guid userId)
        {
            var user = await _userService.GetUserByIdAsync(userId);

            if (user == null)
            {
                return BadRequest("User Does Not Exists");
            }

            try
            {
                await _userService.DeleteAsync(userId);
            }
            catch (KeyNotFoundException)
            {
                return BadRequest("User Does Not Exists");
            }

            return Ok(new { message = "User Delete Successfully", user });
        }
    }
}
