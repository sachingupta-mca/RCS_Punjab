namespace RcsPunjabCoperateSociety.DTOs;

public class RegistrationAuthorityDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? HindiName { get; set; }
    public string? LocalName { get; set; }
    public int? PrimaryActivityId { get; set; }
}
