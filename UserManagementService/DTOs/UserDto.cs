namespace UserManagementService.DTOs
{
    public class UserDto
    {
        public required string Name { get; set; }
        public string? Email { get; set; }
        public string? Mobile { get; set; }
        public string? Password { get; set; }
        public string? ConfirmPassword { get; set; }
        public string? AadhaarNumber { get; set; }
        public string? IPAddress { get; set; }
        public required string Country { get; set; }
        public required string State { get; set; }
        public required string District { get; set; }
        public required string Block { get; set; }
    }
}
