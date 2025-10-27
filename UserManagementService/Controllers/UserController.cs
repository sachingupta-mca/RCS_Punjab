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
        public UserController(IUserService userService, IUserRoleService userRoleService)
        {
            _userService = userService;
            _userRoleService = userRoleService;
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

        //UpdateUser
        //EditUser
        //DeleteUser
    }
}