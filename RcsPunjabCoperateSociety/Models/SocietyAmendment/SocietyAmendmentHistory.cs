namespace RcsPunjabCoperateSociety.Models.SocietyAmendment
{
    public class SocietyAmendmentHistory
    {
        public long HistoryId { get; set; }
        public Guid AmendmentId { get; set; }

        public string Action { get; set; } = string.Empty;
        public string? FromStatus { get; set; }
        public string? ToStatus { get; set; }

        public Guid PerformedBy { get; set; }
        public string PerformedRole { get; set; } = string.Empty;

        public string? PendingWithRole { get; set; }
        public string? Remarks { get; set; }

        public DateTime ActionAt { get; set; }
    }
}
