namespace RcsPunjabCoperateSociety.DTOs
{
    public class AuditCalendarDto
    {
        public Guid CalendarId { get; set; }
        public int SocietyId { get; set; }
        public long CircleId { get; set; }
        public string? FinancialYear { get; set; }
        public int? ScheduledMonth { get; set; }
        public string? Status { get; set; }
    }
    public class SubmitCalendarDto
    {
        public string? FinancialYear { get; set; }
        public List<int>? CircleIds { get; set; }
    }
    public class ForwardDto { public string? Comments { get; set; } }
    public class RejectDto { public string? Comments { get; set; } }
    public class ApproveDto { public string? Comments { get; set; } }

    public class ChangeRequestDto
    {
        public int ToMonth { get; set; }
        public string? Reason { get; set; }
    }

    public class DecisionDto
    {
        public bool Approve { get; set; }
        public string? Comments { get; set; }
    }
    public class ActualDateDto
    {
        public string? ActualAuditDate { get; set; }
    }

}
