using System;

namespace RcsPunjabCoperateSociety.Models.Workflow;

public sealed record WorkflowNoteRecord
{
    public Guid NoteId { get; init; }
    public Guid ApplicationId { get; init; }
    public string Visibility { get; init; } = "internal";
    public string Message { get; init; } = string.Empty;
    public Guid CreatedByUserId { get; init; }
    public string CreatedByName { get; init; } = string.Empty;
    public DateTime CreatedOn { get; init; }
    public DateTime UpdatedOn { get; init; }
}
