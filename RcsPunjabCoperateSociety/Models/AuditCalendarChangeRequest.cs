namespace RcsPunjabCoperateSociety.Models
{
    public class AuditCalendarChangeRequest
    {
        public long RequestId { get; set; }
        public long CalendarId { get; set; }
        public Guid InspectorId { get; set; }
        public string? FinancialYear { get; set; }
        public int FromMonth { get; set; }
        public int ToMonth { get; set; }
        public string? Reason { get; set; }
        //public ChangeRequestStatus Status { get; set; } = ChangeRequestStatus.PENDING;
        public string? Status { get; set; }
        public string? RequestedByName { get; set; }
        public string? DecisionByName { get; set; }
        public DateTime? CreatedDate { get; set; }
    }

    public enum ChangeRequestStatus { PENDING, APPROVED, REJECTED }
}
