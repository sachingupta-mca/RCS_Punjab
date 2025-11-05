using UserManagementService.DTOs;
using UserManagementService.ViewModels;
using UserManagementService.Enums;  

namespace UserManagementService.Services.Interface
{
    public interface IOtpService
    {
        Task<string> GenerateOtpAsync(string target, string channel);
        Task<bool> ValidateChannelAsync(OtpEntryDto request);
        Task<bool> ValidatePasswordAsync(string target, string Password);
        Task<bool> ValidateOtpAsync(string target, string channel, string otp);
        Task<bool> CanSendOtpAsync(OtpEntryDto request);
    }
}
