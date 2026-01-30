namespace RcsPunjabCoperateSociety.Models.AnnualReturn
{
    public class AnnualReturnDocument
    {
        public long DocumentId { get; set; }
        public Guid AnnualReturnId { get; set; }

        public string DocumentType { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public string StoredFileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;

        public DateTime UploadedAt { get; set; }
        public string MimeType { get; set; } = string.Empty;
        public long FileSize { get; set; }

        public Guid UploadedBy { get; set; }

        public bool IsActive { get; set; }
    }
}
