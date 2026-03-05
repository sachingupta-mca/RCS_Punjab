namespace RcsPunjabCoperateSociety.Models.SocietyAmendment
{
    public class SocietyAmendmentDocument
    {
        public long DocumentId { get; set; }
        public Guid AmendmentId { get; set; }

        public string DocumentType { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public string StoredFileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;

        public DateTime UploadedAt { get; set; }
        public string MimeType { get; set; } = string.Empty;
        public long FileSize { get; set; }

        public Guid UploadedBy { get; set; }
        // public string UploadedRole { get; set; } = string.Empty;

        public bool IsActive { get; set; }
    }
}
