namespace RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Responses
{
    public class AmendmentDocumentResponseDto
    {
        public string DocumentType { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime UploadedAt { get; set; }
    }
}
