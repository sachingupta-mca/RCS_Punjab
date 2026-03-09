namespace RcsPunjabCoperateSociety.Models;

public class RegistrationAuthority
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? HindiName { get; set; }
    public string? LocalName { get; set; }
    public int? PrimaryActivityId { get; set; }
}
