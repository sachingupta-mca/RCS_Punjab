using System;

namespace RcsPunjabCoperateSociety.Models;

public class AuditSocietyQuestionnaire
{
    public Guid Id { get; set; }
    public int SocietyTypeId { get; set; }
    public string Question { get; set; } = string.Empty; 
    
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}