using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class OtpEntryDto
    {
        public string Target { get; set; } // Email or Mobile
        public OtpChannel Channel { get; set; } // 'email' or 'mobile'
    }
}
