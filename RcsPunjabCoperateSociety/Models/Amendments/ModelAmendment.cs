namespace Models.Amendments
{
    public class ModelAmendment
    {
        public Guid ModelAmendmentId { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string PdfPath { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
    }
}
