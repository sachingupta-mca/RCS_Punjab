using System;

namespace RcsPunjabCoperateSociety.Models.Workflow;

public sealed record WorkflowHistoryRow
{
    public Guid ApplicationId { get; init; }
    public Guid HistoryId { get; init; }
    public string? FromStatusCode { get; init; }
    public string ToStatusCode { get; init; } = string.Empty;
    public string? ActorRoleKey { get; init; }
    public string? TargetRoleKey { get; init; }
    public DateTime ActionOn { get; init; }
    public string? Remarks { get; init; }
}
