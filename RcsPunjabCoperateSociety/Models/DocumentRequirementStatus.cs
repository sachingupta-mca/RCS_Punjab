namespace RcsPunjabCoperateSociety.Models;

public class DocumentRequirementStatus
{
    public int DocumentTypeId { get; set; }
    public string DocumentTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DocumentUploadDetail? Document { get; set; }
}
