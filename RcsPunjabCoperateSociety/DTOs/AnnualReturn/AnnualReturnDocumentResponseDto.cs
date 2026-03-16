namespace RcsPunjabCoperateSociety.DTOs.AnnualReturn
{
    public class AnnualReturnDocumentResponseDto
    {
        public string DocumentType { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime UploadedAt { get; set; }
    }
}
