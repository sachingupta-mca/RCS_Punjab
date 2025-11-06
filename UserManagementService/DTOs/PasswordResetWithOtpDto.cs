using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class PasswordResetWithOtpDto
    {
        public required string Target { get; set; }
        public OtpChannel Channel { get; set; }
        public required string Otp { get; set; }
        public string OldPassword { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
        
    }
}
