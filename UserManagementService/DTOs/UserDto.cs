namespace UserManagementService.DTOs
{
    public class UserDto
    {
        public string Name { get; set; }
        public string? Email { get; set; }
        public string? Mobile { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
        public string AadhaarNumber { get; set; }
        public string UserType { get; set; }
        public string IPAddress { get; set; }
        public string Country { get; set; }
        public string State { get; set; }
        public string District { get; set; }
        public string Tehsil { get; set; }
        public string Circle { get; set; }
    }
}
