using System;
using System.Collections.Generic;

namespace RcsPunjabCoperateSociety.DTOs;

public class ApplicationRegistrationSummaryDto
{
    public Guid ApplicationId { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string? WorkflowStatus { get; set; }
    public string? WorkflowStatusName { get; set; }
    public string? LatestReturnRemarks { get; set; }
    public DateTime CreatedOn { get; set; }
    public DateTime? SubmittedOn { get; set; }
    public SocietyContactDetailsDto? SocietyContactDetails { get; set; }
    public IList<MemberDetailDto> Members { get; set; } = new List<MemberDetailDto>();
    public IList<DocumentUploadDto> Documents { get; set; } = new List<DocumentUploadDto>();
    public FeeDetailDto? FeeDetail { get; set; }
    public SocietyMasterDto? SocietyDetails { get; set; }
}

public class SocietyContactDetailsDto
{
    public string ProposedSocietyName { get; set; } = string.Empty;
    public int TypeOfSocietyId { get; set; }
    public string TypeOfSocietyName { get; set; } = string.Empty;
    public int ApplicableActId { get; set; }
    public string ApplicableActName { get; set; } = string.Empty;
    public string AreaOfOperations { get; set; } = string.Empty;
    public int DistrictId { get; set; }
    public int BlockId { get; set; }
    public string DistrictName { get; set; } = string.Empty;
    public string PrimaryContactPersonName { get; set; } = string.Empty;
    public string ContactMobile { get; set; } = string.Empty;
    public string SocietyEmail { get; set; } = string.Empty;
    public string ProposedRegisteredAddress { get; set; } = string.Empty;
    public string PinCode { get; set; } = string.Empty;
}

public class SocietyMasterDto
{
    public Guid SocietyId { get; set; }
    public Guid ApplicationId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public DateTime RegistrationDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string RegisteredAddress { get; set; } = string.Empty;
    public string AreaOfOperations { get; set; } = string.Empty;
    public int TypeOfSocietyId { get; set; }
    public int ApplicableActId { get; set; }
    public int DistrictId { get; set; }
    public int BlockId { get; set; }
    public string? CertificateNumber { get; set; }
    public string? CertificatePath { get; set; }
    public DateTime? CertificateIssuedOn { get; set; }
    public Guid? CertificateIssuedBy { get; set; }
    public DateTime CreatedOn { get; set; }
}
