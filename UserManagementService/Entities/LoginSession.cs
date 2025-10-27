namespace UserManagementService.Entities
{
    public class LoginSession
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string Target { get; set; } = default!;
        public string? IpAddress { get; set; }
        public DateTime LoginTime { get; set; }
        public DateTime? LogoutTime { get; set; }
        public bool IsActive { get; set; }
        public string? JwtToken { get; set; }
        public int LoginAttemptCount { get; set; }
        public DateTime LastAttemptTime { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
