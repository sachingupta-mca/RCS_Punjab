using System;

namespace RcsPunjabCoperateSociety.Models;

public class MemberDetail
{
    public Guid MemberId { get; set; }
    public Guid ApplicationId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Aadhaar { get; set; } = string.Empty;
    public string? FullAddress { get; set; }
    public decimal ShareCapital { get; set; }
    public int DesignationId { get; set; }
    public string DesignationName { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
}
