namespace RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Responses
{
    public class AmendmentResponseDto
    {
        public Guid AmendmentId { get; set; }
        public Guid SocietyId { get; set; }

        public string ExistingClauseText { get; set; } = string.Empty;
        public string ProposedClauseText { get; set; } = string.Empty;
        public string JustificationText { get; set; } = string.Empty;

        public DateTime GeneralMeetingDate { get; set; }
        public bool IsModelByeLawAdoption { get; set; }

        public string Status { get; set; } = string.Empty;
        // public string? PendingWithRole { get; set; }

        public bool IsLocked { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? SubmittedAt { get; set; }
    }
}
