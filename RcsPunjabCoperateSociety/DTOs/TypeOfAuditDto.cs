namespace RcsPunjabCoperateSociety.DTOs;

public class TypeOfAuditDto
{
    public int TypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public class TypeOfAuditCreateRequestDto
{
    public string TypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}