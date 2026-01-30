namespace RcsPunjabCoperateSociety.DTOs.AnnualReturn
{
    public class AnnualReturnResponseDto
    {
        public Guid AnnualReturnId { get; set; }
        public Guid SocietyId { get; set; }

        public string FinancialYear { get; set; } = string.Empty;
        public int MembersAdmitted { get; set; } = 0;
        public int MembersTerminated { get; set; } = 0;

        public DateTime? DateOfAgm { get; set; }

        public string Status { get; set; } = string.Empty;
        // public string? PendingWithRole { get; set; }

        public bool IsLocked { get; set; }
        public DateTime FiledAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? SubmittedAt { get; set; }
    }
}
