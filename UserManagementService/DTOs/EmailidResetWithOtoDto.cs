using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class EmailidResetWithOtoDto
    {
        public required string Target { get; set; }
        public OtpChannel Channel { get; set; }
        public required string Otp { get; set; }
        public string EmailID { get; set; }
        
    }
}
