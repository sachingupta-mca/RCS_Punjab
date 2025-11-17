using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class RegisterDto
    {
        public string? MobileNumber { get; set; }
        public string Name { get; set; }
        public string? AadhaarNumber { get; set; }
        public OtpChannel Channel { get; set; }
        public string? Email { get; set; }
        public string? MobileOtp { get; set; }
        public string? EmailOtp { get; set; }
        public string District { get; set; }
        public string Tehsil { get; set; }
        public string Circle { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
    }
}
