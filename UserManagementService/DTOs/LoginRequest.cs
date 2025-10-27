namespace UserManagementService.DTOs
{
    public class LoginRequest
    {
        public string Channel { get; set; }
        public string Target { get; set; }
        public string DeviceId { get; set; } = string.Empty;
    }
}
