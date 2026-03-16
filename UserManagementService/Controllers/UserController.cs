using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using UserManagementService.DTOs;
using UserManagementService.DTOs.Location;
using UserManagementService.DTOs.User;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services.Interface;
using UserManagementService.Enums;
using System.Linq;

//[Route("api/[controller]")] for Internal user creation like OFFICER, ADMIN, SUPERADMIN, JR, DR, AR, Dealing Hand, etc. User
namespace UserManagementService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private enum JurisdictionLimit
        {
            Division,
            District,
            Block
        }

        private sealed class CreateRolePolicy
        {
            public required string Id { get; init; }
            public required string[] MatchRoleKeys { get; init; }
            public required string[] AllowRoleKeys { get; init; }
            public required JurisdictionLimit Limit { get; init; }
            public Dictionary<string, JurisdictionLimit>? ForceTargetLimit { get; init; }
        }

        private static readonly CreateRolePolicy[] CreateRolePolicies =
        {
            new CreateRolePolicy
            {
                Id = "joint-registrar",
                MatchRoleKeys = new[] { "jointregistrar", "jr" },
                AllowRoleKeys = new[] { "deputyregistrar" },
                Limit = JurisdictionLimit.District
            },
            new CreateRolePolicy
            {
                Id = "deputy-registrar",
                MatchRoleKeys = new[] { "deputyregistrar", "dr" },
                AllowRoleKeys = new[]
                {
                    "assistantregistrar",
                    "accountofficer",
                    "dealinghand",
                    "inspector"
                },
                Limit = JurisdictionLimit.District,
                ForceTargetLimit = new Dictionary<string, JurisdictionLimit>
                {
                    ["assistantregistrar"] = JurisdictionLimit.Block
                }
            }
        };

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
            if (!TryGetTokenContext(out var actorUserId, out _))
            {
                return Unauthorized("Unable to resolve the current user.");
            }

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

            var policyResult = await EnforceCreateRolePolicyAsync(actorUserId, role.RoleKey ?? role.RoleName ?? model.RoleKey, model);
            if (policyResult != null)
            {
                return policyResult;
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

        private async Task<IActionResult?> EnforceCreateRolePolicyAsync(
            Guid actorUserId,
            string targetRoleKey,
            RegisterOfficerDto model)
        {
            var actorRoles = await _userRoleService.GetRolesForUserAsync(actorUserId);
            var actorRoleKeys = new HashSet<string>(
                actorRoles
                    .Select(r => NormalizeRoleKey(r.RoleKey ?? r.RoleName))
                    .Where(k => !string.IsNullOrWhiteSpace(k))
            );

            if (actorRoleKeys.Contains("admin") || actorRoleKeys.Contains("systemadministrator"))
            {
                return null;
            }

            var policy = CreateRolePolicies.FirstOrDefault(p =>
                p.MatchRoleKeys.Any(k => actorRoleKeys.Contains(k)));

            if (policy == null)
            {
                return StatusCode(StatusCodes.Status403Forbidden, "You are not allowed to create internal users.");
            }

            var normalizedTargetRole = NormalizeRoleKey(targetRoleKey);
            var allowedTargets = new HashSet<string>(
                policy.AllowRoleKeys.Select(NormalizeRoleKey));
            if (!allowedTargets.Contains(normalizedTargetRole))
            {
                return StatusCode(StatusCodes.Status403Forbidden, "You cannot create users with this role.");
            }

            var hierarchy = await _locationService.GetFullHierarchyAsync(3);
            if (hierarchy == null)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Unable to load location hierarchy.");
            }

            var actorAssignments = await _locationService.GetUserAssignmentsAsync(actorUserId);
            var (actorDivisionCode, actorDistrictCode, actorBlockCode) =
                ResolveActorJurisdiction(actorAssignments, hierarchy);

            if (string.IsNullOrWhiteSpace(actorDivisionCode))
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Your division is not configured.");
            }

            if (policy.Limit == JurisdictionLimit.District && string.IsNullOrWhiteSpace(actorDistrictCode))
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Your district is not configured.");
            }

            if (policy.Limit == JurisdictionLimit.Block && string.IsNullOrWhiteSpace(actorBlockCode))
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Your block is not configured.");
            }

            var targetLimit = policy.ForceTargetLimit != null &&
                              policy.ForceTargetLimit.TryGetValue(normalizedTargetRole, out var forced)
                ? forced
                : policy.Limit;

            var allowed = BuildAllowedJurisdictions(policy.Limit, actorDivisionCode, actorDistrictCode, actorBlockCode, hierarchy);

            var divisionCodes = ParseCodes(model.DivisionCodes);
            var districtCodes = ParseCodes(model.DistrictCodes);
            var blockCodes = ParseCodes(model.BlockCodes);
            var circleCodes = ParseCodes(model.CircleCodes);

            if (targetLimit >= JurisdictionLimit.Division && divisionCodes.Count == 0)
            {
                return BadRequest("Division is required for the selected role.");
            }

            if (targetLimit >= JurisdictionLimit.District && districtCodes.Count == 0)
            {
                return BadRequest("District is required for the selected role.");
            }

            if (targetLimit >= JurisdictionLimit.Block && blockCodes.Count == 0)
            {
                return BadRequest("Block is required for the selected role.");
            }

            if (divisionCodes.Any(code => !allowed.Divisions.Contains(code)))
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Selected division is outside your jurisdiction.");
            }

            if (districtCodes.Any(code => !allowed.Districts.Contains(code)))
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Selected district is outside your jurisdiction.");
            }

            if (blockCodes.Any(code => !allowed.Blocks.Contains(code)))
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Selected block is outside your jurisdiction.");
            }

            if (circleCodes.Any(code => !allowed.Circles.Contains(code)))
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Selected circle is outside your jurisdiction.");
            }

            return null;
        }

        private static (string DivisionCode, string DistrictCode, string BlockCode) ResolveActorJurisdiction(
            UserLocationAssignmentResponse assignments,
            FullLocationHierarchyDto hierarchy)
        {
            var division = FirstCode(assignments.DivisionCodes);
            var district = FirstCode(assignments.DistrictCodes);
            var block = FirstCode(assignments.BlockCodes);

            var districtToDivision = hierarchy.Divisions
                .SelectMany(d => d.Districts.Select(dist => new
                {
                    DistrictCode = dist.DistrictCode.ToString(),
                    DivisionCode = d.DivisionCode.ToString()
                }))
                .ToDictionary(x => x.DistrictCode, x => x.DivisionCode);

            var blockToDistrict = hierarchy.Districts
                .SelectMany(d => d.Blocks.Select(b => new
                {
                    BlockCode = b.BlockCode.ToString(),
                    DistrictCode = d.DistrictCode.ToString()
                }))
                .ToDictionary(x => x.BlockCode, x => x.DistrictCode);

            if (string.IsNullOrWhiteSpace(district) && !string.IsNullOrWhiteSpace(block))
            {
                blockToDistrict.TryGetValue(block, out district);
            }

            if (string.IsNullOrWhiteSpace(division) && !string.IsNullOrWhiteSpace(district))
            {
                districtToDivision.TryGetValue(district, out division);
            }

            return (division ?? string.Empty, district ?? string.Empty, block ?? string.Empty);
        }

        private sealed class AllowedJurisdictions
        {
            public required HashSet<string> Divisions { get; init; }
            public required HashSet<string> Districts { get; init; }
            public required HashSet<string> Blocks { get; init; }
            public required HashSet<string> Circles { get; init; }
        }

        private static AllowedJurisdictions BuildAllowedJurisdictions(
            JurisdictionLimit limit,
            string divisionCode,
            string districtCode,
            string blockCode,
            FullLocationHierarchyDto hierarchy)
        {
            var allowedDivisions = new HashSet<string>();
            var allowedDistricts = new HashSet<string>();
            var allowedBlocks = new HashSet<string>();
            var allowedCircles = new HashSet<string>();

            if (limit == JurisdictionLimit.Division)
            {
                allowedDivisions.Add(divisionCode);
                var districts = hierarchy.Divisions
                    .Where(d => d.DivisionCode.ToString() == divisionCode)
                    .SelectMany(d => d.Districts);
                foreach (var district in districts)
                {
                    allowedDistricts.Add(district.DistrictCode.ToString());
                    foreach (var block in district.Blocks)
                    {
                        allowedBlocks.Add(block.BlockCode.ToString());
                        foreach (var circle in block.Circles)
                        {
                            allowedCircles.Add(circle.Id.ToString());
                        }
                    }
                }
            }
            else if (limit == JurisdictionLimit.District)
            {
                allowedDivisions.Add(divisionCode);
                allowedDistricts.Add(districtCode);
                var district = hierarchy.Districts.FirstOrDefault(d => d.DistrictCode.ToString() == districtCode);
                if (district != null)
                {
                    foreach (var block in district.Blocks)
                    {
                        allowedBlocks.Add(block.BlockCode.ToString());
                        foreach (var circle in block.Circles)
                        {
                            allowedCircles.Add(circle.Id.ToString());
                        }
                    }
                }
            }
            else if (limit == JurisdictionLimit.Block)
            {
                allowedDivisions.Add(divisionCode);
                allowedDistricts.Add(districtCode);
                allowedBlocks.Add(blockCode);
                var block = hierarchy.Blocks.FirstOrDefault(b => b.BlockCode.ToString() == blockCode);
                if (block != null)
                {
                    foreach (var circle in block.Circles)
                    {
                        allowedCircles.Add(circle.Id.ToString());
                    }
                }
            }

            return new AllowedJurisdictions
            {
                Divisions = allowedDivisions,
                Districts = allowedDistricts,
                Blocks = allowedBlocks,
                Circles = allowedCircles
            };
        }

        private static string NormalizeRoleKey(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return new string(value
                .ToLowerInvariant()
                .Where(char.IsLetterOrDigit)
                .ToArray());
        }

        private static List<string> ParseCodes(string? codes)
        {
            if (string.IsNullOrWhiteSpace(codes))
            {
                return new List<string>();
            }

            return codes.Split(',')
                .Select(c => c.Trim())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .ToList();
        }

        private static string FirstCode(string? codes)
        {
            return ParseCodes(codes).FirstOrDefault() ?? string.Empty;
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

            var handler = new JwtSecurityTokenHandler();
            if (!handler.CanReadToken(token))
            {
                return false;
            }

            JwtSecurityToken? jwt;
            try
            {
                jwt = handler.ReadJwtToken(token);
            }
            catch
            {
                return false;
            }

            var idClaim = jwt.Claims.FirstOrDefault(c =>
                c.Type == ClaimTypes.NameIdentifier || c.Type == JwtRegisteredClaimNames.Sub);
            if (idClaim == null || !Guid.TryParse(idClaim.Value, out userId))
            {
                return false;
            }

            var jtiClaim = jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti);
            if (jtiClaim != null && Guid.TryParse(jtiClaim.Value, out var parsedJti))
            {
                jti = parsedJti;
            }

            return true;
        }
    }
}
