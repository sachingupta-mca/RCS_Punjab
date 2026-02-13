using System;
using System.Collections.Generic;

namespace RcsPunjabCoperateSociety.DTOs
{
    /// <summary>
    /// Comprehensive case details response with all related information
    /// </summary>
    public class DisputeCaseDetailsResponseDto
    {
        // Basic Case Information
        public Guid CaseId { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string CourtLevel { get; set; } = string.Empty;
        public string DisputeCategory { get; set; } = string.Empty;
        public string DisputeType { get; set; } = string.Empty;
        
        // Case Details
        public string? Subject { get; set; }
        public string? DescriptionOfDispute { get; set; }
        public string? CauseOfAction { get; set; }
        public string? ReliefClaimed { get; set; }
        public string? ListOfDocumentsReliedUpon { get; set; }
        public bool IsVerified { get; set; }
        
        // Parties Information
        public object PetitionerDetails { get; set; } = new();
        public object RespondentDetails { get; set; } = new();
        
        // Dates
        public DateTime? FilingDate { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime UpdatedOn { get; set; }
        
        // Related Data
        public List<HearingDetailsDto> Hearings { get; set; } = new();
        public List<DocumentDetailsDto> Documents { get; set; } = new();
    }

    /// <summary>
    /// Hearing details for case details view
    /// </summary>
    public class HearingDetailsDto
    {
        public Guid HearingId { get; set; }
        public DateTime HearingDate { get; set; }
        public TimeSpan? HearingTime { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Proceedings { get; set; }
        public string? PartiesAttended { get; set; }
        public DateTime? NextHearingDate { get; set; }
        public bool IsFinalHearing { get; set; }
        public DateTime CreatedOn { get; set; }
    }

    /// <summary>
    /// Document details for case details view
    /// </summary>
    public class DocumentDetailsDto
    {
        public Guid DocumentId { get; set; }
        public int? DocumentTypeId { get; set; }
        public string OriginalFileName { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public DateTime UploadedOn { get; set; }
    }
}
