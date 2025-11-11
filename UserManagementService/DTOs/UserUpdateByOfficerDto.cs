using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class UserUpdateByOfficerDto
    {
        public string MobileNumber { get; set; }
        public string Name { get; set; }
        public RolesList UserType { get; set; }
        public string Email { get; set; }
        public string Locality { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; }
    }
}
