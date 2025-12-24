using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Models
{
    public class Committee
    {
        public long Id { get; set; }
        public long SocietyId { get; set; }
        public DateTime CreatedOn { get; set; }
        public List<CommitteeMember> Members { get; set; } = new();
    }

    public class CommitteeMember
    {
        public string Role { get; set; }          // Chairman, Convenor, Member
        public string Designation { get; set; }   // AR, DR, JR, etc.
        public long OfficerId { get; set; }
    }

    public class Society
    {
        public long Id { get; set; }
        public string SocietyType { get; set; }   // Primary, Central, Apex
        public decimal AnnualIncome { get; set; }
        public long JurisdictionId { get; set; }
    }


}
