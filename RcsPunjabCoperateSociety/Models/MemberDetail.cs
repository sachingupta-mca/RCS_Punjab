using System;

namespace RcsPunjabCoperateSociety.Models;

public class MemberDetail
{
    public Guid MemberId { get; set; }
    public Guid ApplicationId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Aadhaar { get; set; }
    public string? FullAddress { get; set; }
    public decimal ShareCapital { get; set; }
    public int DesignationId { get; set; }
    public string DesignationName { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public string? FathersName { get; set; }
    public int? Age { get; set; }
    public string? Occupation { get; set; }
    public string? Gender { get; set; }
    public string? PhotoUrl { get; set; }
    public string? SignatureUrl { get; set; }
}
