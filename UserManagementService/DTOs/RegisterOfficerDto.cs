using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class RegisterOfficerDto
    {
        public string MobileNumber { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string District { get; set; }
        public string Block { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
    }
}
