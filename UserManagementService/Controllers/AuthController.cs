using Authorization.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Services.Interface;
using UserManagementService.Enums;

//[Route("api/[controller]")] for anonymous user creation like APPLICANT User
namespace UserManagementService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IUserRoleService _userRoleService;
        private readonly IUserService _userService;
        private readonly IOtpService _otpService;
        private readonly ITokenService _tokenService;
        private readonly ILoginSessionService _loginSessionService;
        private readonly ISessionEventService _sessionEventService;
        private readonly IPasswordService _passwordService;
        private readonly IRoleService _roleService;
        private readonly IAuthorizationService _authorizationService;

        public AuthController(IUserRoleService userRoleService, IUserService userService, IOtpService otpService, ITokenService tokenService,
            ILoginSessionService loginSessionService, ISessionEventService sessionEventService, IPasswordService passwordService,
            IRoleService roleService, IAuthorizationService authorizationService)
        {
            _userRoleService = userRoleService;
            _userService = userService;
            _otpService = otpService;
            _tokenService = tokenService;
            _loginSessionService = loginSessionService;
            _sessionEventService = sessionEventService;
            _passwordService = passwordService;
            _roleService = roleService;
            _authorizationService = authorizationService;
        }
        [HttpPost("send-otp")]
        public async Task<IActionResult> SendOtp([FromBody] OtpEntryDto request)
        {
            try
            {
                // var canSend = await _otpService.CanSendOtpAsync(request);
                // if (!canSend)
                // {
                //     return BadRequest("OTP request limit exceeded. Please wait 24 hours or verify an existing OTP.");
                // }
                await _otpService.ValidateChannelAsync(request);
                var normalizedChannel = request.Channel.ToString().ToLower();
                var otp = await _otpService.GenerateOtpAsync(request.Target, normalizedChannel);
                return Ok(new { message = "OTP sent", otp }); // Display OTP for dev/demo
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }

        }
        
        [HttpPost("register-otp")]
        public async Task<IActionResult> RegisterOtp([FromBody] RegisterDto model)
        {
            var normalizedChannel = model.Channel.ToString().ToLower();
            var normalizedMobileNumber = NormalizeOptionalInput(model.MobileNumber);
            var normalizedEmail = NormalizeOptionalInput(model.Email);
            var normalizedMobileOtp = NormalizeOptionalInput(model.MobileOtp);
            var normalizedEmailOtp = NormalizeOptionalInput(model.EmailOtp);

            try
            {
                await _userService.ValidatePasswordAsync(model.Password, model.ConfirmPassword);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            
            if (!string.IsNullOrWhiteSpace(normalizedMobileNumber) && !string.IsNullOrWhiteSpace(normalizedMobileOtp))
            {
                if (!await _otpService.ValidateOtpAsync(normalizedMobileNumber!, normalizedChannel, normalizedMobileOtp!))
                {
                    return Unauthorized("Mobile Invalid OTP");
                }

                var mobileUser = await _userService.GetUserByChannelAsync(normalizedMobileNumber!, normalizedChannel);
                if (mobileUser == null)
                {
                    var newUser = new UserDto
                    {
                        Name = model.Name,
                        Mobile = normalizedMobileNumber,
                        Email = normalizedEmail,
                        // AadhaarNumber = string.IsNullOrEmpty(model.AadhaarNumber) ? string.Empty : "********" + model.AadhaarNumber.TakeLast(4),
                        AadhaarNumber = string.IsNullOrEmpty(model.AadhaarNumber) ? string.Empty : "********" + new string(model.AadhaarNumber.TakeLast(4).ToArray()),
                        Country = "India",
                        State = "3",
                        District = model.District,
                        Block = model.Block,

                        Password = _passwordService.Hash(model.Password),
                        ConfirmPassword = model.ConfirmPassword,
                    };
                    newUser.ConfirmPassword = string.Empty;
                    mobileUser = await _userService.RegisterAsync(newUser);
                    var UserData = await _userService.GetUserByMobileNumberAsync(normalizedMobileNumber);
                    if (UserData != null)
                    {
                        var applicantRole = await _roleService.CheckBeforeCreateAsync("Applicant");
                        if (applicantRole != null && int.TryParse(applicantRole.Id, out var applicantRoleId))
                            await _userRoleService.AssignRoleAsync(UserData.Id, applicantRoleId);
                    }
                    return Ok(new { message = "User Registered Successfully", mobileUser });
                }else
                {
                    return BadRequest("User Already Exists with this Mobile Number");
                }
            }
            else if (!string.IsNullOrWhiteSpace(normalizedEmail) && !string.IsNullOrWhiteSpace(normalizedEmailOtp))
            {
                if (!await _otpService.ValidateOtpAsync(normalizedEmail!, normalizedChannel, normalizedEmailOtp!))
                    return Unauthorized("Email Invalid OTP");

                var emailUser = await _userService.GetUserByChannelAsync(normalizedEmail!, normalizedChannel);
                if (emailUser == null)
                {
                    var newUser = new UserDto
                    {
                        Name = model.Name,
                        Mobile = normalizedMobileNumber,
                        Email = normalizedEmail,
                        // AadhaarNumber = string.IsNullOrEmpty(model.AadhaarNumber) ? string.Empty : "********" + model.AadhaarNumber.TakeLast(4),
                        AadhaarNumber = string.IsNullOrEmpty(model.AadhaarNumber) ? string.Empty : "********" + new string(model.AadhaarNumber.TakeLast(4).ToArray()),
                        Country = "India",
                        State = "3",
                        District = model.District,
                        Block = model.Block,

                        Password = _passwordService.Hash(model.Password),
                        ConfirmPassword = model.ConfirmPassword,
                    };
                    newUser.ConfirmPassword = string.Empty;
                    emailUser = await _userService.RegisterAsync(newUser);
                    var UserData = await _userService.GetUserByEmailAsync(normalizedEmail);
                    if (UserData != null)
                    {
                        var applicantRole = await _roleService.CheckBeforeCreateAsync("Applicant");
                        if (applicantRole != null && int.TryParse(applicantRole.Id, out var applicantRoleId))
                            await _userRoleService.AssignRoleAsync(UserData.Id, applicantRoleId);
                    }
                    return Ok(new { message = "User Registered Successfully",emailUser });
                    

                }else
                {
                    return BadRequest("User Already Exists with this Email Id");
                }
            }

            return BadRequest("Invalid Request");
        }

        [HttpPost("login-otp")]
        public async Task<IActionResult> LoginWithOtp([FromBody] LoginDto model)
        {
            var normalizedChannel = model.Channel.ToString().ToLower();
            if (string.IsNullOrWhiteSpace(normalizedChannel) ||
                string.IsNullOrWhiteSpace(model.Target) ||
                string.IsNullOrWhiteSpace(model.Otp) ||
                string.IsNullOrWhiteSpace(model.Password))
            {
                return BadRequest("Channel, target, OTP, and password are required.");
            }


            var user = await _userService.GetUserEntityByChannelAsync(model.Target, normalizedChannel);

            if (user == null)
            {
                return Unauthorized("Invalid credentials");
            }

            // bool isLocked = await _loginSessionService.IsLockedOutAsync(user.Id, model.Target);
            // if (isLocked)
            // {
            //     return StatusCode(StatusCodes.Status403Forbidden, "Too many failed login attempts. Please try again later.");
            // }

            if (string.IsNullOrWhiteSpace(user.Password) || !_passwordService.Verify(user.Password, model.Password))
            {
                await _loginSessionService.IncrementLoginAttemptAsync(user.Id, model.Target);
                return Unauthorized("Invalid credentials");
            }

            var otpValid = await _otpService.ValidateOtpAsync(model.Target, normalizedChannel, model.Otp);
            if (!otpValid)
            {
                await _loginSessionService.IncrementLoginAttemptAsync(user.Id, model.Target);
                return Unauthorized("Invalid OTP, PLEASE TRY WITH NEW OTP!!!");
            }

            await _loginSessionService.ResetLoginAttemptsAsync(user.Id, model.Target);
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var token = await _tokenService.GenerateJwtAndRefreshToken(user.Id, ipAddress);
            await _loginSessionService.EndActiveSessionAsync(user.Id);
            await _loginSessionService.CreateAsync(new CreateSessionDto
            {
                UserId = user.Id,
                Target = model.Target,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                JwtToken = token.AccessToken
            });

            await _sessionEventService.LogEventAsync(new SessionEventDto
            {
                EventType = "login",
                ActorUserId = user.Id,
                TargetUserId = user.Id,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                Reason = "Login successful"
            });

            return Ok(token);
        }

        private static string? NormalizeOptionalInput(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();
            if (trimmed.Equals("null", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Equals("[null]", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return trimmed;
        }
        [Authorize(Policy = AppPermissions.AuthUpdateJurisdiction)]
        [Authorize(Policy = AppPermissions.AuthUpdateProfile)]
        [HttpPut("Update")]
        public async Task<IActionResult> UpdateUser([FromBody] UserUpdateDto model)
        {
            if (!TryGetTokenContext(out var userId, out var jti))
            {
                return Unauthorized("Unable to resolve the current user.");
            }

            var usersResult = await _userService.GetUserByIdAsync(userId);

            if (usersResult != null)
            {
                var requestedDistrict = (model.District ?? string.Empty).Trim();
                var requestedBlock = (model.Block ?? string.Empty).Trim();
                var currentDistrict = (usersResult.District ?? string.Empty).Trim();
                var currentBlock = (usersResult.Block ?? string.Empty).Trim();
                var wantsJurisdictionChange =
                    !string.Equals(requestedDistrict, currentDistrict, StringComparison.Ordinal) ||
                    !string.Equals(requestedBlock, currentBlock, StringComparison.Ordinal);

                if (wantsJurisdictionChange)
                {
                    var auth = await _authorizationService.AuthorizeAsync(
                        User,
                        AppPermissions.AuthUpdateJurisdiction);
                    if (!auth.Succeeded)
                    {
                        return Forbid();
                    }
                }

                var newUser = new UserDto
                {
                    Name = model.Name,
                    Country = "India",
                    State = "3",  // Punjab state code (consistent with registration)
                    // District & Block come from request; frontend only sends them
                    // when the user holds the auth:update_jurisdiction permission
                    District = wantsJurisdictionChange ? requestedDistrict : currentDistrict,
                    Block    = wantsJurisdictionChange ? requestedBlock : currentBlock,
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

        [HttpPut("forgot-password-otp")]
        public async Task<IActionResult> ForgotPasswordWithOtp([FromBody] ForgotPasswordWithOtpDto model)
        {
            var normalizedChannel = model.Channel.ToString().ToLower();
            var user = await _userService.GetUserEntityByChannelAsync(model.Target, normalizedChannel);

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
            if (model.Channel == OtpChannel.mobile)
            {
                if (string.IsNullOrWhiteSpace(model.Target) || string.IsNullOrWhiteSpace(model.Otp))
                {
                    return BadRequest("Mobile number and OTP are required for password reset via mobile.");
                }
            }
            else if (model.Channel == OtpChannel.email)
            {
                if (string.IsNullOrWhiteSpace(model.Target) || string.IsNullOrWhiteSpace(model.Otp))
                {
                    return BadRequest("Email and OTP are required for password reset via email.");
                }
            }
            else
            {
                return BadRequest("Invalid channel provided for password reset.");
            }

            var otpValid = await _otpService.ValidateOtpAsync(model.Target!, normalizedChannel, model.Otp!);
            if (!otpValid)
            {
                return BadRequest("Invalid OTP, PLEASE TRY WITH NEW OTP!!!");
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
        
        [Authorize(Policy = AppPermissions.AuthPasswordReset)]
        [HttpPut("password-reset")]
        public async Task<IActionResult> PasswordReset([FromBody] PasswordResetDto model)
        {
            if (!TryGetTokenContext(out var userId, out var jti))
            {
                return Unauthorized("Unable to resolve the current user.");
            }

            var user = await _userService.GetUserEntityByIdAsync(userId);

            if (user == null)
            {
                return BadRequest("User Does Not Exists");
            }

            var loginTarget = user.Mobile ?? user.Email ?? "unknown";

            if (string.IsNullOrWhiteSpace(model.OldPassword))
            {
                return BadRequest("Old password is required.");
            }

            if (string.IsNullOrWhiteSpace(user.Password) || !_passwordService.Verify(user.Password, model.OldPassword))
            {
                await _loginSessionService.IncrementLoginAttemptAsync(user.Id, loginTarget);
                return Unauthorized("Old Password is Not Matched!!!");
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
            await _loginSessionService.ResetLoginAttemptsAsync(user.Id, loginTarget);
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
        [Authorize(Policy = AppPermissions.AuthMobileReset)]
        [HttpPut("number-reset")]
        public async Task<IActionResult> MobileReset([FromBody] MobileResetWithOtoDto model)
        {
            var normalizedChannel = model.Channel.ToString().ToLower();
            if (!TryGetTokenContext(out var userId, out var jti))
            {
                return Unauthorized("Unable to resolve the current user.");
            }

            var user = await _userService.GetUserEntityByIdAsync(userId);

            if (user == null)
            {
                return Unauthorized("Invalid credentials");
            }
            
            if (model.Channel == OtpChannel.mobile)
            {
                if (string.IsNullOrWhiteSpace(model.Target) || string.IsNullOrWhiteSpace(model.Otp))
                {
                    return BadRequest("Mobile number and OTP are required for Mobile Number reset.");
                }
            }
            else
            {
                return BadRequest("Invalid channel provided for mobile reset.");
            }

            var otpValid = await _otpService.ValidateOtpAsync(model.Target!, normalizedChannel, model.Otp!);
            if (!otpValid)
            {
                return BadRequest("Invalid OTP, PLEASE TRY WITH NEW OTP!!!");
            }

            await _userService.UpdateMobileAsync(user.Id, model.Mobile);
            await _loginSessionService.ResetLoginAttemptsAsync(user.Id, model.Target!);
            await _loginSessionService.EndActiveSessionAsync(user.Id);

            await _sessionEventService.LogEventAsync(new SessionEventDto
            {
                EventType = "mobile_reset",
                ActorUserId = user.Id,
                TargetUserId = user.Id,
                Target = model.Target!,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                Reason = $"Mobile reset via {normalizedChannel}"
            });

            return Ok(new { message = "Mobile reset successfully" });
        }

        [Authorize(Policy = AppPermissions.AuthEmailReset)]
        [HttpPut("Emailid-reset")]
        public async Task<IActionResult> EmailidReset([FromBody] EmailidResetWithOtoDto model)
        {
            var normalizedChannel = model.Channel.ToString().ToLower();
            if (!TryGetTokenContext(out var userId, out var jti))
            {
                return Unauthorized("Unable to resolve the current user.");
            }

            var user = await _userService.GetUserEntityByIdAsync(userId);

            if (user == null)
            {
                return Unauthorized("Invalid credentials");
            }
            
            if (model.Channel == OtpChannel.email)
            {
                if (string.IsNullOrWhiteSpace(model.Target) || string.IsNullOrWhiteSpace(model.Otp))
                {
                    return BadRequest("Email and OTP are required for Email reset.");
                }
            }
            else
            {
                return BadRequest("Invalid channel provided for email reset.");
            }

            var otpValid = await _otpService.ValidateOtpAsync(model.Target!, normalizedChannel, model.Otp!);
            if (!otpValid)
            {
                return BadRequest("Invalid OTP, PLEASE TRY WITH NEW OTP!!!");
            }

            await _userService.UpdateEmailIDAsync(user.Id, model.EmailID);
            await _loginSessionService.ResetLoginAttemptsAsync(user.Id, model.Target!);
            await _loginSessionService.EndActiveSessionAsync(user.Id);

            await _sessionEventService.LogEventAsync(new SessionEventDto
            {
                EventType = "emailid_reset",
                ActorUserId = user.Id,
                TargetUserId = user.Id,
                Target = model.Target!,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                Reason = $"Emailid reset via {normalizedChannel}"
            });

            return Ok(new { message = "Emailid reset successfully" });
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
        {
            if (!ModelState.IsValid || request == null)
                return BadRequest("Refresh token is required");

            var refreshToken = request.RefreshToken?.Trim();
            if (string.IsNullOrEmpty(refreshToken))
                return BadRequest("Refresh token is required");

            var tokenRecord = await _tokenService.GetByTokenAsync(refreshToken);
            if (tokenRecord == null)
                return Unauthorized("Invalid or expired refresh token");

            if (tokenRecord.IsRevoked)
            {
                await _tokenService.InvalidateAllForUserAsync(tokenRecord.UserId);
                return Unauthorized("Invalid or expired refresh token");
            }

            if (tokenRecord.ExpiresAt <= DateTime.UtcNow)
            {
                await _tokenService.InvalidateAsync(tokenRecord.Id);
                return Unauthorized("Invalid or expired refresh token");
            }

            var currentIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
            var response = await _tokenService.GenerateJwtAndRefreshToken(tokenRecord, currentIp);
            return Ok(response);
        }

        [HttpPost]
        [Route("logout")]
        public async Task<IActionResult> Logout()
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

            // 2. Mark session inactive
            await _loginSessionService.EndActiveSessionAsync(userId);

            // 3. Log event
            await _sessionEventService.LogEventAsync(new SessionEventDto
            {
                ActorUserId = callerId,
                Target = string.Empty,
                Reason = callerId == userId ? "User Logged Out" : $"User {userId} logged out by {callerId}",
                TargetUserId = userId,
                EventType = "logout",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            });

            return Ok(new { message = "Logged out successfully" });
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
