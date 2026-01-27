namespace RcsPunjabCoperateSociety.Models.SocietyAmendment
{
    public class SocietyAmendment
    {
        public Guid AmendmentId { get; set; }
        public Guid SocietyId { get; set; }

        public string ExistingClauseText { get; set; } = string.Empty;
        public string ProposedClauseText { get; set; } = string.Empty;
        public string JustificationText { get; set; } = string.Empty;

        public DateTime? GeneralMeetingDate { get; set; }
        public bool IsModelByeLawAdoption { get; set; }

        public string Status { get; set; } = string.Empty;
        // public string? PendingWithRole { get; set; }

        public bool IsLocked { get; set; }

        public Guid CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }

        public Guid? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // public Guid? SubmittedBy { get; set; }
        public DateTime? SubmittedAt { get; set; }
    }
}
