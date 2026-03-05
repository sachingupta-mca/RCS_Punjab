using System;
using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

public class MemberDetailDto
{
    public Guid? MemberId { get; set; }

    [Required]
    [MaxLength(256)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\d{12}$")]
    public string Aadhaar { get; set; } = string.Empty;

    [MaxLength(512)]
    public string? FullAddress { get; set; }

    [Range(0, double.MaxValue)]
    public decimal ShareCapital { get; set; }

    [Required]
    public int DesignationId { get; set; }

    [MaxLength(256)]
    public string? FathersName { get; set; }

    public int? Age { get; set; }

    [MaxLength(256)]
    public string? Occupation { get; set; }

    [MaxLength(50)]
    public string? Gender { get; set; }
}
