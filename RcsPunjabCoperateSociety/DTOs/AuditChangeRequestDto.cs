namespace RcsPunjabCoperateSociety.DTOs
{
    public class AuditChangeRequestDto
    {
        public long CalendarId { get; set; }
        public Guid UserId { get; set; }
        public int FromMonth { get; set; }
        public int ToMonth { get; set; }
        public string? Reason { get; set; }
        public string? Status { get; set; }
        public string? FinancialYear { get; set; }
    }
    public class ChangeRequestApproval
    {
        public long ChangeRequestId { get; set; }
        public Guid UserId { get; set; }
        public string Status { get; set; }
    }
}
