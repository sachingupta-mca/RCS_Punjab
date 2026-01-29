using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Models
{
    public class Committee
    {
        public long Id { get; set; }
        public Guid SocietyId { get; set; }
        public string CommitteeLevel { get; set; } = null!; // AR_LEVEL, DR_LEVEL, etc.
        public Guid ChairmanUserId { get; set; }
        public Guid ConvenorUserId { get; set; }
        public string Status { get; set; } = "ACTIVE";
        public DateTime CreatedOn { get; set; }
        public List<CommitteeMember> Members { get; set; } = new();
    }

    public static class CommitteeLevels
    {
        public const string ARLevel = "AR_LEVEL";
        public const string DRLevel = "DR_LEVEL";
        public const string JRLevel = "JR_LEVEL";
        public const string ChiefLevel = "CHIEF_LEVEL";
    }

    public class CommitteeMember
    {
        public long Id { get; set; }
        public long CommitteeId { get; set; }
        public Guid UserId { get; set; }
        public string Role { get; set; } = null!; // CHAIRMAN, CONVENOR, MEMBER
        public string Designation { get; set; } = null!;
    }

    public class SocietyInfo
    {
        public Guid Id { get; set; }
        public string? SocietyType { get; set; }   // Primary, Central, Apex
        public decimal AnnualIncome { get; set; }
        public long JurisdictionId { get; set; }
    }


}
