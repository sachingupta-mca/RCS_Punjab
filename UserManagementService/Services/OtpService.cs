using AutoMapper;
using Microsoft.Extensions.Configuration;
using UserManagementService.ViewModels;
using UserManagementService.Repositories.Interface;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Services.Interface;
using UserManagementService.Enums;

namespace UserManagementService.Services
{
    public class OtpService : IOtpService
    {
        private readonly IOtpRepository _otpRepository;
        private readonly IConfiguration _config;

        private readonly IHttpContextAccessor _httpContextAccessor;
        public OtpService(IOtpRepository otpRepository, IHttpContextAccessor httpContextAccessor, IConfiguration config)
        {
            _otpRepository = otpRepository;
            _httpContextAccessor = httpContextAccessor;
            _config = config;
        }
        private string IpAddress =>
         _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";


        public async Task<string> GenerateOtpAsync(string target, string channel)
        {
            channel = channel.ToLowerInvariant();
            var otp = new Random().Next(100000, 999999).ToString();
            await _otpRepository.SaveOtpAsync(new OtpEntry { Target = target, Channel = channel, Otp = otp, IPAddress = IpAddress });
            Console.WriteLine($"[OTP] Sending {otp} to {target} via {channel}");
            return otp;
        }
        
        public async Task<bool> ValidateOtpAsync(string target, string channel, string otp)
        {
            var record = await _otpRepository.GetLatestOtpAsync(target, channel, otp);
            if (record == null)
                return false;

            if (record.IsVerified)
                return false;

            if (record.CreatedAt < DateTime.UtcNow.AddMinutes(-5)) // expired after 5 mins
                return false;

            if (!string.Equals(record.Otp.Trim(), otp.Trim(), StringComparison.OrdinalIgnoreCase))
                return false;

            // mark verified safely
            await _otpRepository.MarkVerifiedAsync(record.Id);
            return true;
        }
        public async Task<bool> ValidatePasswordAsync(string target, string Password)
        {
            var record = await _otpRepository.GetLatestPasswordAsync(target);
            if (record == null)
                return false;

            if (record.IsVerified)
                return false;

            if (record.CreatedAt < DateTime.UtcNow.AddMinutes(-5)) // expired after 5 mins
                return false;

            // mark verified safely
            await _otpRepository.MarkVerifiedAsync(record.Id);
            return true;
        }

        public async Task<bool> CanSendOtpAsync(OtpEntryDto request)
        {
            var channel = request.Channel.ToString().ToLowerInvariant();
            var recentOtps = (await _otpRepository.GetOtpsInLast24HoursAsync(request.Target, channel)).ToList();

            if (recentOtps.Count == 0)
            {
                return true;
            }

            var maxConsecutiveUnverified = _config.GetValue<int?>("OtpSettings:MaxConsecutiveUnverifiedOtps") ?? 5;
            var maxUnverifiedIn24Hours = _config.GetValue<int?>("OtpSettings:MaxUnverifiedOtpsIn24Hours") ?? 100;

            var consecutiveUnverified = 0;
            foreach (var otp in recentOtps)
            {
                if (otp.IsVerified)
                {
                    break;
                }

                consecutiveUnverified++;
                if (consecutiveUnverified >= maxConsecutiveUnverified)
                {
                    return false;
                }
            }

            var totalUnverified = recentOtps.Count(o => !o.IsVerified);
            if (totalUnverified >= maxUnverifiedIn24Hours)
            {
                return false;
            }

            return true;
        }
        public Task<bool> ValidateChannelAsync(OtpEntryDto request)
        {
            if (!Enum.IsDefined(typeof(OtpChannel), request.Channel))
            {
                throw new ArgumentException("Invalid channel. Must be '0' for Mobile or '1' for Email.");
            }

            if (request.Channel == OtpChannel.mobile)
            {
                if (string.IsNullOrWhiteSpace(request.Target) || !request.Target.All(char.IsDigit))
                    throw new ArgumentException("Invalid mobile number. Please provide digits only.");
            }
            else if (request.Channel == OtpChannel.email)
            {
                if (string.IsNullOrWhiteSpace(request.Target) || !request.Target.Contains("@"))
                    throw new ArgumentException("Invalid email address. Please provide a valid email.");
            }
            return Task.FromResult(true);
        }
    }
}
