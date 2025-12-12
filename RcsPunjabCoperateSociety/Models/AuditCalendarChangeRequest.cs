namespace RcsPunjabCoperateSociety.Models
{
    public class AuditCalendarChangeRequest
    {
        public Guid ChangeReqId { get; set; }
        public Guid CalendarId { get; set; }
        public Guid RequestedById { get; set; }
        public int FromMonth { get; set; }
        public int ToMonth { get; set; }
        public string Reason { get; set; } = default!;
        public ChangeRequestStatus Status { get; set; } = ChangeRequestStatus.PENDING;
        public Guid? DecisionById { get; set; }
        public DateTime? DecisionAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public enum ChangeRequestStatus { PENDING, APPROVED, REJECTED }
}
