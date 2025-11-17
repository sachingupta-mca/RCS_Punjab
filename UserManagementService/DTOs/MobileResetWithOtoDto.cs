using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class MobileResetWithOtoDto
    {
        public required string Target { get; set; }
        public OtpChannel Channel { get; set; } = 0;
        public required string Otp { get; set; }
        public string Mobile { get; set; }
        
    }
}
