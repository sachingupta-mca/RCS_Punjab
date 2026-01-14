namespace RcsPunjabCoperateSociety.DTOs
{
    public class AuditCalendarDto
    {
        public Guid UserId { get; set; }
        public Guid SocietyId { get; set; }
        public long CircleId { get; set; }
        public string? FinancialYear { get; set; }
        public int? FromScheduledMonth { get; set; }
        public int? ToScheduledMonth { get; set; }
        public string? Status { get; set; }
        public long CalendarId { get; set; }
    }
    public class StatusAuditCalendarDto
    {
        public long CalendarId { get; set; }
        public Guid UserId { get; set; }
        public string? Status { get; set; }
    }
    public class ReportAuditCalendarDto
    {
        public long CalendarId { get; set; }
        public Guid UserId { get; set; }
        public string? ReportType { get; set; }
    }


}
