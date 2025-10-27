namespace UserManagementService.Entities
{
    public class SessionEvent
    {
        public Guid Id { get; set; }
        public string EventType { get; set; } = default!;
        public Guid ActorUserId { get; set; }
        public Guid TargetUserId { get; set; }
        public string DeviceId { get; set; } = default!;
        public string? IpAddress { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
