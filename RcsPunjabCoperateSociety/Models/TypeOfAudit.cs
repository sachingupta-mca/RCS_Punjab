namespace RcsPunjabCoperateSociety.Models;

public class TypeOfAudit
{
    public int TypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}
