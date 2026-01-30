namespace RcsPunjabCoperateSociety.DTOs
{
    public class AuditCalendarDto
    {
        public Guid CalendarId { get; set; }
        public Guid SocietyId { get; set; }
        public string FinancialYear { get; set; }
        public int ScheduledMonth { get; set; }
        public DateTime? ActualAuditDate { get; set; }
        public Guid UserId { get; set; }
        public string? ActionCode { get; set; }
        public bool CrossAuditFlag { get; set; }
    }
    public class StatusAuditCalendarDto
    {
        public long CalendarId { get; set; }
        public Guid UserId { get; set; }
        public string? ActionCode { get; set; }
    }

    // To be Removed
    public class ReportAuditCalendarDto
    {
        public long CalendarId { get; set; }
        public Guid UserId { get; set; }
        public string? ReportType { get; set; }
    }


}
