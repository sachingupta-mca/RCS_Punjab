using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections;
using System.Security.Claims;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services.Interface;
using UserManagementService.Enums;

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
        private const int MaxPageSize = 100;
        public UserController(IUserService userService, IUserRoleService userRoleService, ILoginSessionService loginSessionService,ISessionEventService sessionEventService , IPasswordService passwordService)
        {
            _userService = userService;
            _userRoleService = userRoleService;
            _sessionEventService = sessionEventService;
            _loginSessionService = loginSessionService;
            _passwordService = passwordService;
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
            var normalizedChannel = "";
            normalizedChannel = model.MobileNumber != null ? OtpChannel.mobile.ToString() : OtpChannel.email.ToString();
            try
            {
                await _userService.ValidatePasswordAsync(model.Password, model.ConfirmPassword);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }

            if (!string.IsNullOrWhiteSpace(model.MobileNumber))
            {

                var mobileUser = await _userService.GetUserByChannelAsync(model.MobileNumber, normalizedChannel);
                if (mobileUser == null)
                {
                    var newUser = new UserDto
                    {
                        Name = model.Name,
                        Mobile = model.MobileNumber,
                        Email = model.Email,
                        Country = "India",
                        State = "Punjab",
                        District = model.District,
                        Tehsil = model.Tehsil,
                        Circle = model.Circle,
                        Password = _passwordService.Hash(model.Password),
                        ConfirmPassword = model.ConfirmPassword,
                    };
                    newUser.ConfirmPassword = string.Empty;
                    mobileUser = await _userService.RegisterAsync(newUser);

                    // assign a default role to the user.

                    return Ok(new { message = "User Registered Successfully", mobileUser });
                }
                else
                {
                    return BadRequest("User Already Exists with this Mobile Number");
                }
            }
            else if (!string.IsNullOrWhiteSpace(model.Email))
            {
                //check the number of unverified otps for a channel after last successful attempt in a day or hour. if it is higher than 3 then throw lockedout for 1 hour message.

                var emailUser = await _userService.GetUserByChannelAsync(model.Email, normalizedChannel);
                if (emailUser == null)
                {
                    var newUser = new UserDto
                    {
                        Name = model.Name,
                        Mobile = model.MobileNumber,
                        Email = model.Email,
                        Country = "India",
                        State = "Punjab",
                        District = model.District,
                        Tehsil = model.Tehsil,
                        Circle = model.Circle,
                        Password = _passwordService.Hash(model.Password),
                        ConfirmPassword = model.ConfirmPassword,
                    };
                    newUser.ConfirmPassword = string.Empty;
                    emailUser = await _userService.RegisterAsync(newUser);

                    // assign a default role to the user.

                    return Ok(new { message = "User Registered Successfully" });

                }
                else
                {
                    return BadRequest("User Already Exists with this Email Id");
                }
            }

            return BadRequest("Invalid Request");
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
                    Tehsil = model.Tehsil,
                    Circle = model.Circle,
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
