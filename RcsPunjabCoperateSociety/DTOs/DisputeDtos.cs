using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace RcsPunjabCoperateSociety.DTOs
{
    public class DisputeCaseDetailsDto
    {
        public Guid? CaseId { get; set; }
        
        [Required]
        public RcsPunjabCoperateSociety.Enums.CourtLevel CourtLevel { get; set; }
        
        [Required]
        public RcsPunjabCoperateSociety.Enums.DisputeCategory DisputeCategory { get; set; }
        
        [Required]
        public RcsPunjabCoperateSociety.Enums.DisputeType DisputeType { get; set; }
    }

    public class DisputeCasePartyDetailsDto
    {
        [Required]
        public Guid CaseId { get; set; }
        
        [Required]
        public object PetitionerDetails { get; set; } = new();
        
        [Required]
        public object RespondentDetails { get; set; } = new();
    }

    public class DisputeCaseParticularsDto
    {
        [Required]
        public Guid CaseId { get; set; }
        
        public string? Subject { get; set; }
        
        [Required]
        public string DescriptionOfDispute { get; set; } = string.Empty;
        
        [Required]
        public string CauseOfAction { get; set; } = string.Empty;
        
        [Required]
        public string ReliefClaimed { get; set; } = string.Empty;
        
        public string? ListOfDocumentsReliedUpon { get; set; }
    }

    public class DisputeCaseSubmissionDto
    {
        [Required]
        public Guid CaseId { get; set; }
        
        [Required]
        [Range(typeof(bool), "true", "true", ErrorMessage = "You must accept the verification.")]
        public bool IsVerified { get; set; }
    }
    
    // Kept for backward compatibility if needed, or can be removed if full migration is done.
    public class DisputeCaseRegistrationDto
    {
        [Required]
        public RcsPunjabCoperateSociety.Enums.CourtLevel CourtLevel { get; set; }
        
        [Required]
        public RcsPunjabCoperateSociety.Enums.DisputeCategory DisputeCategory { get; set; }
        
        [Required]
        public RcsPunjabCoperateSociety.Enums.DisputeType DisputeType { get; set; }
        
        [Required]
        public object PetitionerDetails { get; set; } = new();
        
        [Required]
        public object RespondentDetails { get; set; } = new();
        
        public string? Subject { get; set; }
        
        [Required]
        public string DescriptionOfDispute { get; set; } = string.Empty;
        
        [Required]
        public string CauseOfAction { get; set; } = string.Empty;
        
        [Required]
        public string ReliefClaimed { get; set; } = string.Empty;

        public string? ListOfDocumentsReliedUpon { get; set; }

        [Required]
        [Range(typeof(bool), "true", "true", ErrorMessage = "You must accept the verification.")]
        public bool IsVerified { get; set; }
        
        public Guid? ApplicantUserId { get; set; } 
    }

    public class DisputeCaseSummaryDto
    {
        public Guid CaseId { get; set; }
        public string? CaseNumber { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? CourtLevel { get; set; }
        public string? Subject { get; set; }
        public DateTime CreatedOn { get; set; }
    }
    
    public class DisputeDocumentUploadDto
    {
        [Required]
        public IFormFile File { get; set; } = null!;
        public int? DocumentTypeId { get; set; }
    }
    public class DisputeCaseViewDto
    {
        public Guid CaseId { get; set; }
        public string? CaseNumber { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedOn { get; set; }
        
        public string? CourtLevel { get; set; }
        public string? DisputeCategory { get; set; }
        public string? DisputeType { get; set; }
        
        public object PetitionerDetails { get; set; } = new();
        public object RespondentDetails { get; set; } = new();
        
        public string? Subject { get; set; }
        public string? DescriptionOfDispute { get; set; }
        public string? CauseOfAction { get; set; }
        public string? ReliefClaimed { get; set; }
        public string? ListOfDocumentsReliedUpon { get; set; }
        
        public bool IsVerified { get; set; }
        public Guid? ApplicantUserId { get; set; }
        public Guid? CreatedByUserId { get; set; }
    }

    // ==================== MONITORING DTOs ====================

    /// <summary>
    /// Inbox item for court officers - shows FILED cases awaiting acceptance
    /// </summary>
    public class DisputeMonitoringInboxItemDto
    {
        public Guid CaseId { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string PetitionerName { get; set; } = string.Empty;
        public string RespondentName { get; set; } = string.Empty;
        public DateTime FilingDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string CourtLevel { get; set; } = string.Empty;
    }

    /// <summary>
    /// Causelist item - shows cases scheduled for hearing on a specific date
    /// </summary>
    public class DisputeCauselistItemDto
    {
        public Guid CaseId { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public DateTime HearingDate { get; set; }
        public TimeSpan? HearingTime { get; set; }
        public string PetitionerName { get; set; } = string.Empty;
        public string RespondentName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>
    /// Dashboard statistics for a court level
    /// </summary>
    public class DisputeDashboardStatisticsDto
    {
        public int TotalPending { get; set; }
        public int TotalDisposed { get; set; }
        public int TotalFiled { get; set; }
        public int TodaysHearings { get; set; }
        public string CourtLevel { get; set; } = string.Empty;
    }

    /// <summary>
    /// Overwatch metrics for DR/JR to monitor subordinate courts
    /// </summary>
    public class DisputeOverwatchCourtDto
    {
        public string CourtLevel { get; set; } = string.Empty;
        public string CourtName { get; set; } = string.Empty;
        public int PendingCases { get; set; }
        public int DisposedCases { get; set; }
        public int NewFilings { get; set; }
    }

    /// <summary>
    /// Public case tracking - read-only view for litigants
    /// </summary>
    public class PublicCaseTrackingDto
    {
        public string CaseNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string PetitionerName { get; set; } = string.Empty;
        public string RespondentName { get; set; } = string.Empty;
        public DateTime? FilingDate { get; set; }
        public DateTime? NextHearingDate { get; set; }
        public List<HearingRecordDto> Hearings { get; set; } = new();
        public string? FinalOrderPath { get; set; }
    }

    /// <summary>
    /// Hearing record for public display (no internal notes)
    /// </summary>
    public class HearingRecordDto
    {
        public DateTime HearingDate { get; set; }
        public string? Proceedings { get; set; }
        public DateTime? NextHearingDate { get; set; }
    }

    /// <summary>
    /// Detailed hearing information for court officers
    /// </summary>
    public class DisputeHearingDto
    {
        public Guid HearingId { get; set; }
        public Guid CaseId { get; set; }
        public DateTime HearingDate { get; set; }
        public TimeSpan? HearingTime { get; set; }
        public string? Proceedings { get; set; }
        public string? InternalNotes { get; set; }
        public DateTime? NextHearingDate { get; set; }
        public string Status { get; set; } = "SCHEDULED";
        public Guid? ConductedBy { get; set; }
        public DateTime CreatedOn { get; set; }
        public Guid? CreatedBy { get; set; }
        public DateTime UpdatedOn { get; set; }
        public Guid? UpdatedBy { get; set; }
    }

    /// <summary>
    /// Request DTO for creating/scheduling a hearing
    /// </summary>
    public class CreateHearingDto
    {
        [Required]
        public Guid CaseId { get; set; }
        public DateTime HearingDate { get; set; }
        public string? HearingTime { get; set; }
        public string? InternalNotes { get; set; }
        public Guid? CreatedBy { get; set; }
        public string Status { get; set; } = "SCHEDULED";
    }

    /// <summary>
    /// Request DTO for updating hearing proceedings
    /// </summary>
    public class UpdateHearingDto
    {
        [Required]
        public Guid HearingId { get; set; }
        
        public string? Proceedings { get; set; }
        public string? HearingTime { get; set; }
        public string? InternalNotes { get; set; }
        public DateTime? NextHearingDate { get; set; }
        
        [Required]
        public string Status { get; set; } = "SCHEDULED";
    }
    public class PaginatedResult<T>
    {
        public IReadOnlyCollection<T> Items { get; set; } = new List<T>();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
    }
}
