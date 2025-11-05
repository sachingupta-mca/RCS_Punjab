using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class LoginDto
    {
        public required string Target { get; set; }
        public OtpChannel Channel { get; set; }
        public required string Otp { get; set; }
        public required string Password { get; set; }
    }
}
