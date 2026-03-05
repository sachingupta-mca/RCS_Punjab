using System;

namespace RcsPunjabCoperateSociety.Models.Workflow;

public class WorkflowForwardedFileRecord
{
    public Guid ForwardId { get; set; }
    public Guid ApplicationId { get; set; }
    public string ForwardTo { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = "application/octet-stream";
    public string StoragePath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
}
