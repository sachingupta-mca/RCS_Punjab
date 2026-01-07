namespace RcsPunjabCoperateSociety.DTOs
{
    public class CommitteeMemberDto
    {
        public string Role { get; set; }
        public string Designation { get; set; }
        public long OfficerId { get; set; }
    }
    public class CommitteeResponseDto
    {
        public long CommitteeId { get; set; }
        public long SocietyId { get; set; }
        public List<CommitteeMemberDto> Members { get; set; }
    }
    public class CommitteeDto
    {
        public long SocietyId { get; set; }
        public string SocietyType { get; set; }
        public decimal AnnualIncome { get; set; }
    }
    public class CommitteeCreateRequestDto
    {
        public long SocietyId { get; set; }
        public long ReportId { get; set; }
    }
    public enum SocietyType
    {
        Primary,
        Central,
        Apex
    }
}
