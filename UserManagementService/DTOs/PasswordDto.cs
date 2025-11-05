using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class PasswordDto
    {
        public string MobileNumber { get; set; }
        public string Email { get; set; }
        public OtpChannel Channel { get; set; } // 'email' or 'mobile'
        public string MobileOtp { get; set; }
        public string EmailOtp { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
    }
}
