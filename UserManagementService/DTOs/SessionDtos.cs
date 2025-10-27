namespace UserManagementService.DTOs
{
    public class CreateSessionDto
    {
        public Guid UserId { get; set; }
        public string Target { get; set; } = default!;
        public string? IpAddress { get; set; }
        public string? JwtToken { get; set; }
    }

    public class SessionEventDto
    {
        public string EventType { get; set; } = default!;
        public Guid ActorUserId { get; set; }
        public Guid TargetUserId { get; set; }
        public string Target { get; set; } = default!;
        public string? IpAddress { get; set; }
        public string? Reason { get; set; }
    }
}
