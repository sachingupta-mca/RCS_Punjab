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
        
        public Guid? ApplicantUserId { get; set; }
        public Guid? CreatedByUserId { get; set; }
    }

    public class DisputeCasePartyDetailsDto
    {
        [Required]
        public Guid CaseId { get; set; }
        
        [Required]
        public object PetitionerDetails { get; set; } = new();
        
        [Required]
        public object RespondentDetails { get; set; } = new();
        
        public Guid UpdatedByUserId { get; set; }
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

        public Guid UpdatedByUserId { get; set; }
    }

    public class DisputeCaseSubmissionDto
    {
        [Required]
        public Guid CaseId { get; set; }
        
        [Required]
        [Range(typeof(bool), "true", "true", ErrorMessage = "You must accept the verification.")]
        public bool IsVerified { get; set; }
        
        public Guid SubmittedByUserId { get; set; }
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
}
