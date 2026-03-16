using System;
using System.Text.Json.Serialization;

namespace RcsPunjabCoperateSociety.Models
{
    public class DisputeCase
    {
        public Guid CaseId { get; set; }
        public string? CaseNumber { get; set; }
        public string Status { get; set; } = string.Empty;
        
        public string? CourtLevel { get; set; }
        public string? DisputeCategory { get; set; }
        public string? DisputeType { get; set; }
        
        public string? PetitionerDetails { get; set; }
        public string? RespondentDetails { get; set; }
        
        public string? Subject { get; set; }
        public string? DescriptionOfDispute { get; set; }
        public string? CauseOfAction { get; set; }
        public string? ReliefClaimed { get; set; }
        public string? ListOfDocumentsReliedUpon { get; set; }
        public bool IsVerified { get; set; }
        
        public DateTime? FilingDate { get; set; }
        public DateTime CreatedOn { get; set; }
        public Guid? CreatedBy { get; set; }
        public DateTime UpdatedOn { get; set; }
        public Guid? UpdatedBy { get; set; }
    }

    public class DisputeDocument
    {
        public Guid DocumentId { get; set; }
        public Guid CaseId { get; set; }
        public int? DocumentTypeId { get; set; }
        public string? OriginalFileName { get; set; }
        public string? StoragePath { get; set; }
        public long FileSizeBytes { get; set; }
        public DateTime UploadedOn { get; set; }
        public Guid? UploadedBy { get; set; }
    }
}
