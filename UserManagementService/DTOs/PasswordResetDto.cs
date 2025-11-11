using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class PasswordResetDto
    {
        public string OldPassword { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
        
    }
}
