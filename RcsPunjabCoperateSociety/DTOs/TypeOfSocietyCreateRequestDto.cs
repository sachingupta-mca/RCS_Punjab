using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

public class TypeOfSocietyCreateRequestDto
{
    [Required]
    [MaxLength(100)]
    public string TypeName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
    
    public int AuditTypeId { get; set; }
}
