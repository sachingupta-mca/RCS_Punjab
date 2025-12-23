using System.Text.Json;

namespace RcsPunjabCoperateSociety.Models
{
    public class AuditReport
    {
        public long ReportId { get; set; }
        public long CalendarId { get; set; }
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
        public string ParaStatus { get; set; } = "ACTIVE";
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
