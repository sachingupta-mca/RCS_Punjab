using System.Collections.Generic;
using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface IOtpRepository
    {
        Task SaveOtpAsync(OtpEntry entry);
        Task<IEnumerable<OtpEntry>> GetOtpsInLast24HoursAsync(string target, string channel);
        Task<OtpEntry?> GetLatestPasswordAsync(string target);
        Task<OtpEntry?> GetLatestOtpAsync(string target, string channel, string otp);
        Task MarkVerifiedAsync(Guid id);
        
    }
}
