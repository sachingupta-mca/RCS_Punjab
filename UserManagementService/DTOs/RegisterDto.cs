using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class RegisterDto
    {
        public string? MobileNumber { get; set; }
        public required string Name { get; set; }
        public string? AadhaarNumber { get; set; }
        public OtpChannel Channel { get; set; }
        public string? Email { get; set; }
        public string? MobileOtp { get; set; }
        public string? EmailOtp { get; set; }
        public required string District { get; set; }
        public required string Block { get; set; }
        public required string Password { get; set; }
        public required string ConfirmPassword { get; set; }
    }
}
