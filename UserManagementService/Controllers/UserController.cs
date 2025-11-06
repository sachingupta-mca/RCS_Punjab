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
        public UserController(IUserService userService, IUserRoleService userRoleService, ILoginSessionService loginSessionService,ISessionEventService sessionEventService , IPasswordService passwordService)
        {
            _userService = userService;
            _userRoleService = userRoleService;
            _sessionEventService = sessionEventService;
            _loginSessionService = loginSessionService;
            _passwordService = passwordService;
        }

        [Authorize(Policy = AppPermissions.ViewAllUsers)]
        [HttpGet("mobile/{mobile}")]
        public async Task<IActionResult> GetByMobile(string mobile, string channel)
        {
            var result = await _userService.GetUserByChannelAsync(mobile, channel);
            return result == null ? NotFound() : Ok(result);
        }

        [Authorize(Policy = AppPermissions.ViewAllUsers)]
        [HttpGet("email/{email}")]
        public async Task<IActionResult> GetByEmail(string email, string channel)
        {
            var result = await _userService.GetUserByChannelAsync(email, channel);
            return result == null ? NotFound() : Ok(result);
        }

        [Authorize(Policy = AppPermissions.ViewLimitedUsers)]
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

        [Authorize(Policy = AppPermissions.ViewLimitedUsers)]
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

        [Authorize(Policy = AppPermissions.ViewLimitedUsers)]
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

        [Authorize(Policy = AppPermissions.ViewAllUsers)]
        [HttpGet("GetAllUsers")]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _userService.GetAllUserAsync();

            if (users == null || !users.Any())
                return NotFound();

            return Ok(users);
        }

        [Authorize(Policy = AppPermissions.ViewAllUsers)]
        [HttpGet("GetUserById/{userId}")]
        public async Task<IActionResult> GetUserById(Guid userId)
        {
            
            var usersResult = await _userService.GetUserByIdAsync(userId);

            if (usersResult == null)
                return NotFound();

            return Ok(usersResult);
        }

        [Authorize(Policy = AppPermissions.ViewAllUsers)]
        [HttpGet("GetUserByName/{userName}")]
        public async Task<IActionResult> GetUserByName(string userName)
        {
            var usersResult = await _userService.GetUserByNameAsync(userName);

            if (usersResult == null)
                return NotFound();

            return Ok(usersResult);
        }

        [Authorize(Policy = AppPermissions.ManageNodalOfficers)]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto model)
        {
            var normalizedChannel = model.Channel.ToString().ToLower();
            var normalizedUserType = model.UserType.ToString().ToLower();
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
                        AadhaarNumber = string.IsNullOrEmpty(model.AadhaarNumber) ? string.Empty : "********" + model.AadhaarNumber.TakeLast(4),
                        UserType = normalizedUserType,
                        City = model.City,
                        Country = model.Country,
                        Locality = model.Locality,
                        State = model.State,
                        Password = _passwordService.Hash(model.Password),
                        ConfirmPassword = model.ConfirmPassword,
                    };
                    newUser.ConfirmPassword = null;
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
                        AadhaarNumber = string.IsNullOrEmpty(model.AadhaarNumber) ? string.Empty : "********" + model.AadhaarNumber.TakeLast(4),
                        UserType = normalizedUserType,
                        City = model.City,
                        Country = model.Country,
                        Locality = model.Locality,
                        State = model.State,
                        Password = _passwordService.Hash(model.Password),
                        ConfirmPassword = model.ConfirmPassword,
                    };
                    newUser.ConfirmPassword = null;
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

        [Authorize(Policy = AppPermissions.ManageNodalOfficers)]
        [HttpPut("password-reset")]
        public async Task<IActionResult> PasswordReset([FromBody] PasswordResetDto model)
        {
            var normalizedChannel = model.Channel.ToString().ToLower();
            var user = await _userService.GetUserEntityByChannelAsync(model.Target, normalizedChannel);
            
            //Need to work on old password validation for Nodal Officers RCS user
            // var Currentuser = await _userService.GetUserEntityByChannelAsync(model.Target, normalizedChannel);

            // if (string.IsNullOrWhiteSpace(Currentuser.Password) || !_passwordService.Verify(Currentuser.Password, model.OldPassword))
            // {
            //     await _loginSessionService.IncrementLoginAttemptAsync(user.Id, model.Target);
            //     return Unauthorized("Old Password is Not Matched!!!");
            // }

            if (user == null)
            {
                return Unauthorized("Invalid credentials");
            }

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
            await _loginSessionService.ResetLoginAttemptsAsync(user.Id, model.Target!);
            await _loginSessionService.EndActiveSessionAsync(user.Id);

            await _sessionEventService.LogEventAsync(new SessionEventDto
            {
                EventType = "password_reset",
                ActorUserId = user.Id,
                TargetUserId = user.Id,
                Target = model.Target!,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                Reason = $"Password reset via {normalizedChannel}"
            });

            return Ok(new { message = "Password reset successfully" });
        }

        [Authorize(Policy = AppPermissions.ViewAllUsers)]

        [HttpPut]
        [Route("{userId}")]
        public async Task<IActionResult> UpdateUser(Guid userId, [FromBody] RegisterDto model)
        {
            var normalizedUserType = model.UserType.ToString().ToLower();
            var usersResult = await _userService.GetUserByIdAsync(userId);

            if (usersResult != null)
            {
                var newUser = new UserDto
                {
                    Name = model.Name,
                    Mobile = model.MobileNumber,
                    Email = model.Email,
                    AadhaarNumber = string.IsNullOrEmpty(model.AadhaarNumber) ? string.Empty : "********" + model.AadhaarNumber.TakeLast(4),
                    UserType = normalizedUserType,
                    City = model.City,
                    Country = model.Country,
                    Locality = model.Locality,
                    State = model.State
                };
                newUser.ConfirmPassword = null;

                usersResult = await _userService.UpdateAsync(userId, newUser);

                return Ok(new { message = "User Update Successfully", usersResult });
            }
            else
            {
                return BadRequest("User Does Not Exists");
            }
        }

        [Authorize(Policy = AppPermissions.ViewAllUsers)]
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

        [Authorize(Policy = AppPermissions.ViewAllUsers)]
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
