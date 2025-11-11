using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class ForgotPasswordWithOtpDto
    {
        public required string Target { get; set; }
        public OtpChannel Channel { get; set; }
        public required string Otp { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
        
    }
}
