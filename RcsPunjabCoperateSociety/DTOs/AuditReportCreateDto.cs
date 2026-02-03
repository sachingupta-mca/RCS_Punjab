using System.Text.Json;

namespace RcsPunjabCoperateSociety.DTOs
{
    public class AuditReportCreateDto
    {
        public Guid CalendarId { get; set; }
        public string ReportType { get; set; } = null!;
        public string? NormalAuditType { get; set; }
        public string? SpecialAuditType { get; set; }
        public JsonElement? ReportContentStructured { get; set; }
        public string? ReportContentFreeText { get; set; }
        public Guid UsedID { get; set; }
        public short StatusValue { get; set; } = 0;
        public List<AuditParaDto>? Paras { get; set; }
    }


    public class AuditParaDto
    {
        public int ParaNumber { get; set; }
        public string ParaDescription { get; set; } = null!;
        public decimal? AmountInvolved { get; set; }
    }

    public class SubmitAuditReportDto
    {
        public long ReportId { get; set; }
    }
    public class AuditReportUpdateDto
    {
        public long ReportId { get; set; }
        public Guid UsedID { get; set; }
        public string ReportType { get; set; } = null!;
        public string? NormalAuditType { get; set; }
        public string? SpecialAuditType { get; set; }
        public string? ReportContentStructured { get; set; }
        public string? ReportContentFreeText { get; set; }
        public bool Status { get; set; }
        public List<AuditParaDto>? Paras { get; set; }
    }
    public class AuditReportDeleteDto
    {
        public long ReportId { get; set; }
        public Guid UsedID { get; set; }
        public bool Status { get; set; }
    }

}
