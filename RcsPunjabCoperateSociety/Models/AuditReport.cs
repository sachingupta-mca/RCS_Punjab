using System.Text.Json;

namespace RcsPunjabCoperateSociety.Models
{
    public class AuditReport
    {
        public long ReportId { get; set; }
        public Guid CalendarId { get; set; }
        public string ReportType { get; set; } = null!;
        public string? NormalAuditType { get; set; }
        public string? SpecialAuditType { get; set; }
        public string? ReportContentStructured { get; set; }
        public string? ReportContentFreeText { get; set; }
        public string Status { get; set; } = AuditConstants.DRAFT;
        public Guid CreatedBy { get; set; }
        public DateTime CreatedOn { get; set; }
        public List<AuditPara> Paras { get; set; } = new();
    }

    public class AuditPara
    {
        public long ParaId { get; set; }
        public long ReportId { get; set; }
        public int ParaNumber { get; set; }
        public string ParaDescription { get; set; } = null!;
        public decimal? AmountInvolved { get; set; }
        public string ParaStatus { get; set; } = AuditParaStatus.Active;

        // Workflow fields
        public string? SocietyReplyText { get; set; }
        public string? SocietyEvidencePath { get; set; }
        public string? MeetingProceedingsPath { get; set; }
        public Guid? RemovedByUserID { get; set; }
        public DateTime? RemovedAt { get; set; }
    }

    public static class AuditParaStatus
    {
        public const string Active = "ACTIVE";
        public const string ReplySubmitted = "REPLY_SUBMITTED";
        public const string PendingChairmanApproval = "PENDING_CHAIRMAN_APPROVAL";
        public const string ParaRemoved = "PARA_REMOVED";
        public const string Rejected = "REJECTED";
    }
    public static class AuditConstants
    {
        public const string NORMAL = "NORMAL";
        public const string SPECIAL = "SPECIAL";
        public const string APEX = "APEX";

        public const string DRAFT = "DRAFT";
        public const string PENDING = "PENDING";
        public const string COMPLETED = "COMPLETED";
    }

}
