using System.Numerics;

namespace RcsPunjabCoperateSociety.Models
{
    public class InspectorAuditCalendar
    {
        public Guid CalendarId { get; set; }
        public Guid SocietyId { get; set; }
        public string FinancialYear { get; set; }
        public int ScheduledMonth { get; set; }
        public DateTime? ActualAuditDate { get; set; }
        public Guid UserId { get; set; }
        public string? Status { get; set; }
        public bool CrossAuditFlag { get; set; }
    }
    public class SrAuditorAuditCalendar
    {
        public long CalendarId { get; set; }
        public Guid SocietyId { get; set; }
        public string FinancialYear { get; set; }
        public int ScheduledMonth { get; set; }
        public DateTime? ActualAuditDate { get; set; }
        public long AssignedInspectorID { get; set; }
        public string Status { get; set; }
        public long ApprovedByID{ get; set; } 
        public bool CrossAuditFlag { get; set; }
    }
    public class AuditOfficerAuditCalendar
    {
        public long CalendarId { get; set; }
        public Guid SocietyId { get; set; }
        public string FinancialYear { get; set; }
        public int ScheduledMonth { get; set; }
        public DateTime? ActualAuditDate { get; set; }
        public long AssignedInspectorID { get; set; }
        public string Status { get; set; }
        public long ApprovedByID{ get; set; } 
        public bool CrossAuditFlag { get; set; }
    }
    //public class AuditCalendar
    //{
    //    public long CalendarId { get; set; }
    //    public int SocietyId { get; set; }
    //    public long blockId { get; set; }
    //    public string FinancialYear { get; set; } = default!;
    //    public int ScheduledMonth { get; set; } // 1..12
    //    public DateTime? ActualAuditDate { get; set; }
    //    public Guid InspectorId { get; set; }
    //    public DateTime? inspector_audit_date { get; set; }
    //    public CalendarStatus Status { get; set; } = CalendarStatus.DRAFT;
    //    public Guid SrAuditorId { get; set; }
    //    public DateTime? SrAuditorAuditDate { get; set; }
    //    public Guid AuditOfficer { get; set; }
    //    public DateTime? AuditOfficerAuditDate { get; set; }
    //    public bool CrossAuditFlag { get; set; }
    //    public string? Comments { get; set; }
    //    public string? RejectionReason { get; set; }
    //    public byte[]? RowVersion { get; set; }

    //}
    public enum CalendarStatus
    {
        DRAFT,
        PENDING_SR_AUDITOR,
        PENDING_AUDIT_OFFICER,
        APPROVED,
        REJECTED
    }

}
