using System;

namespace RcsPunjabCoperateSociety.DTOs;

public class AuditSocietyQuestionnaireDto
{
    public Guid Id { get; set; }
    public int SocietyTypeId { get; set; }
    public object? Question { get; set; } 
    public DateTime CreatedAt { get; set; }
}