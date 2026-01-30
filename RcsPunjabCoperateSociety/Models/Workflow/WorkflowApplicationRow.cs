using System;

namespace RcsPunjabCoperateSociety.Models.Workflow;

public sealed record WorkflowApplicationRow
{
    public Guid ApplicationId { get; init; }
    public string ApplicationNumber { get; init; } = string.Empty;
    public int StatusId { get; init; }
    public string? CurrentStatusCode { get; init; }
    public string? AssignedRole { get; init; }
    public DateTime CreatedOn { get; init; }
    public DateTime? SubmittedOn { get; init; }
    public string? ProposedSocietyName { get; init; }
    public string? AreaOfOperations { get; init; }
    public string? PrimaryContactPersonName { get; init; }
    public string? ContactMobile { get; init; }
    public string? SocietyEmail { get; init; }
    public string? ProposedRegisteredAddress { get; init; }
    public decimal? FeeAmount { get; init; }
    public int? TotalMembers { get; init; }
    public decimal? TotalShareCapital { get; init; }
    public string Module { get; init; } = "Registration";
}
