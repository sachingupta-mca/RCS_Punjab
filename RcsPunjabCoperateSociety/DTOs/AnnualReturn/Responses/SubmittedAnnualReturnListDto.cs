namespace RcsPunjabCoperateSociety.DTOs.AnnualReturn.Responses
{
    public class SubmittedAnnualReturnListDto
    {
        public Guid AnnualReturnId { get; set; }
        public Guid SocietyId { get; set; }
        public string FinancialYear { get; set; } = string.Empty;
        public DateTime? DateOfAgm { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? SubmittedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
