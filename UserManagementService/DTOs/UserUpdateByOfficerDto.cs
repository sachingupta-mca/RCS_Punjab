using UserManagementService.Enums;

namespace UserManagementService.DTOs
{
    public class UserUpdateByOfficerDto
    {
        public string Name { get; set; }

        public RolesList UserType { get; set; }
        public string District { get; set; }
        public string Tehsil { get; set; }
        public string Circle { get; set; }
    }
}
