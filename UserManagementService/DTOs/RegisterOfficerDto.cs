using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class RegisterOfficerDto
    {
        public string? MobileNumber { get; set; }
        public required string Name { get; set; }
        public string? Email { get; set; }
        public required string Password { get; set; }
        public required string ConfirmPassword { get; set; }
        public required string RoleKey { get; set; }
        public string? StateCodes { get; set; }
        public string? DivisionCodes { get; set; }
        public string? DistrictCodes { get; set; }
        public string? BlockCodes { get; set; }
        public string? CircleCodes { get; set; }
    }
}
