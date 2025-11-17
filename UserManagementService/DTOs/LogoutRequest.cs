namespace UserManagementService.DTOs
{
    public class LogoutRequest
    {
        public Guid? UserId { get; set; }
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }
    }
}
