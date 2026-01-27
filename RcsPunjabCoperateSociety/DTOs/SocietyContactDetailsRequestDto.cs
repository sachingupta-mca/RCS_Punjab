using System;
using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

public class SocietyContactDetailsRequestDto
{
    // DTO for Society Contact Details
    public Guid? ApplicationId { get; set; }

    [Required]
    public Guid ApplicantUserId { get; set; }

    [Required]
    public Guid CreatedByUserId { get; set; }

    [Required]
    [MaxLength(256)]
    public string ProposedSocietyName { get; set; } = string.Empty;

    [Required]
    public int TypeOfSocietyId { get; set; }

    [Required]
    public int ApplicableActId { get; set; }

    [Required]
    [MaxLength(512)]
    public string AreaOfOperations { get; set; } = string.Empty;

    [Required]
    public int DistrictId { get; set; }

    [Required]
    public int BlockId { get; set; }

    [Required]
    [MaxLength(128)]
    public string PrimaryContactPersonName { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\d{10}$")]
    public string ContactMobile { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string SocietyEmail { get; set; } = string.Empty;

    [Required]
    [MaxLength(512)]
    public string ProposedRegisteredAddress { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\d{6}$")]
    public string PinCode { get; set; } = string.Empty;
}
