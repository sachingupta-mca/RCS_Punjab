using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

public class ApplicableActCreateRequestDto
{
    [Required]
    [MaxLength(150)]
    public string ActName { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Range(0, double.MaxValue)]
    public decimal RegistrationFee { get; set; }

    public bool IsActive { get; set; } = true;
}
