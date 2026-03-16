namespace RcsPunjabCoperateSociety.DTOs;

public class ApplicableActDto
{
    public int ActId { get; set; }
    public string ActName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal RegistrationFee { get; set; }
    public bool IsActive { get; set; }
}
