using System;

namespace RcsPunjabCoperateSociety.Models;

public class DocumentUploadDetail
{
    public Guid DocumentId { get; set; }
    public Guid ApplicationId { get; set; }
    public int DocumentTypeId { get; set; }
    public string DocumentTypeName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedOn { get; set; }
    public Guid UploadedBy { get; set; }
}
