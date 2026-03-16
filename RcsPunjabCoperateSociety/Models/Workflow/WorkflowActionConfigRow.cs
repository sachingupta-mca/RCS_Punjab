using System;

namespace RcsPunjabCoperateSociety.Models.Workflow;

public sealed record WorkflowActionConfigRow
{
    public string ActionCode { get; init; } = string.Empty;
    public string ActionName { get; init; } = string.Empty;
    public string FromStatusCode { get; init; } = string.Empty;
    public string ToStatusCode { get; init; } = string.Empty;
    public Guid PermissionId { get; init; }
    public bool RemarksRequired { get; init; }
    public bool RequiresChecklist { get; init; }
    public string? Description { get; init; }
}
