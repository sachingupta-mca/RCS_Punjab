namespace RcsPunjabCoperateSociety.Models;

public class TypeOfSociety
{
    public int TypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int AuditTypeId { get; set; }
}
