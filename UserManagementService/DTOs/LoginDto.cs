namespace UserManagementService.DTOs
{
    public class LoginDto
    {
        public required string Channel { get; set; }
        public required string Target { get; set; }
        public string Password { get; set; }
    }
}
