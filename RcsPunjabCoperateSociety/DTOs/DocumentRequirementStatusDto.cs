namespace RcsPunjabCoperateSociety.DTOs;

public class DocumentRequirementStatusDto
{
    public int DocumentTypeId { get; set; }
    public string DocumentTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsUploaded { get; set; }
    public DocumentUploadDto? Document { get; set; }
}
