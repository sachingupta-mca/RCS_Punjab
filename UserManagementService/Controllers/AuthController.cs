using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Services.Interface;
using UserManagementService.Enums;

namespace UserManagementService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IOtpService _otpService;
        private readonly ITokenService _tokenService;
        private readonly ILoginSessionService _loginSessionService;
        private readonly ISessionEventService _sessionEventService;
        private readonly IPasswordService _passwordService;

        public AuthController(IUserService userService, IOtpService otpService, ITokenService tokenService,
            ILoginSessionService loginSessionService, ISessionEventService sessionEventService, IPasswordService passwordService)
        {
            _userService = userService;
            _otpService = otpService;
            _tokenService = tokenService;
            _loginSessionService = loginSessionService;
            _sessionEventService = sessionEventService;
            _passwordService = passwordService;
        }
        //need to check if the user should be created before sending otp as someone might try to throttle the db or missuse this endpoint. - Done
        //We can check for number of unverified otps for a channel after the last successful attempt in a day or hour. - Done
        //We also need to check if a total number of unverified otps in a row is more than 100 then stop sending otps for a day and log an alert. - Done
        [HttpPost("send-otp")]
        public async Task<IActionResult> SendOtp([FromBody] OtpEntryDto request)
        {
            try
            {
                var canSend = await _otpService.CanSendOtpAsync(request);
                if (!canSend)
                {
                    return BadRequest("OTP request limit exceeded. Please wait 24 hours or verify an existing OTP.");
                }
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
            try
            {
                await _userService.ValidatePasswordAsync(model.Password, model.ConfirmPassword);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            
            if (!string.IsNullOrWhiteSpace(model.MobileNumber) && !string.IsNullOrWhiteSpace(model.MobileOtp))
            {
                //check the number of unverified otps for a channel after last successful attempt in a day or hour. if it is higher than 3 then throw lockedout for 1 hour message.

                if (!await _otpService.ValidateOtpAsync(model.MobileNumber, normalizedChannel, model.MobileOtp))
                {
                    return Unauthorized("Mobile Invalid OTP");
                }

                var mobileUser = await _userService.GetUserByChannelAsync(model.MobileNumber, normalizedChannel);
                if (mobileUser == null)
                {
                    var newUser = new UserDto
                    {
                        Name = model.Name,
                        Mobile = model.MobileNumber,
                        Email = model.Email,
                        AadhaarNumber = string.IsNullOrEmpty(model.AadhaarNumber) ? string.Empty : "********" + model.AadhaarNumber.TakeLast(4),
                        UserType = "Applicant",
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
                }else
                {
                    return BadRequest("User Already Exists with this Mobile Number");
                }
            }
            else if (!string.IsNullOrWhiteSpace(model.Email) && !string.IsNullOrWhiteSpace(model.EmailOtp))
            {
                //check the number of unverified otps for a channel after last successful attempt in a day or hour. if it is higher than 3 then throw lockedout for 1 hour message.

                if (!await _otpService.ValidateOtpAsync(model.Email, normalizedChannel, model.EmailOtp))
                    return Unauthorized("Email Invalid OTP");

                var emailUser = await _userService.GetUserByChannelAsync(model.Email, normalizedChannel);
                if (emailUser == null)
                {
                    var newUser = new UserDto
                    {
                        Name = model.Name,
                        Mobile = model.MobileNumber,
                        Email = model.Email,
                        AadhaarNumber = string.IsNullOrEmpty(model.AadhaarNumber) ? string.Empty : "********" + model.AadhaarNumber.TakeLast(4),
                        UserType = "Applicant",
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

            bool isLocked = await _loginSessionService.IsLockedOutAsync(user.Id, model.Target);
            if (isLocked)
            {
                return Forbid("Too many failed login attempts. Please try again later.");
            }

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
                return Unauthorized("Invalid OTP");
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
        
        [HttpPut("password-reset")]
        public async Task<IActionResult> PasswordReset([FromBody] PasswordResetDto model)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized("Unable to resolve the logged-in user.");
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
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var callerIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            Guid.TryParse(callerIdStr, out var callerId);
            var jti = User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;

            // 1. Revoke refresh token (prefer the matching jti, fall back to all)
            if (!string.IsNullOrEmpty(jti) && callerId == userId && callerId != Guid.Empty)
                await _tokenService.InvalidateByUserAndJtiAsync(userId, jti);
            else
                await _tokenService.InvalidateAllForUserAsync(userId);

            // 2. Mark session inactive
            await _loginSessionService.EndActiveSessionAsync(userId);

            // 3. Log event
            await _sessionEventService.LogEventAsync(new SessionEventDto
            {
                ActorUserId = callerId != Guid.Empty ? callerId : userId,
                Target = null,
                Reason = callerId == Guid.Empty || callerId == userId ? "User Logged Out" : $"User {userId} logged out by {callerId}",
                TargetUserId = userId,
                EventType = "logout",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            });

            return Ok(new { message = "Logged out successfully" });
        }
    }
}
