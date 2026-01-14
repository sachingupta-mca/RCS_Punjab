using System;

namespace RcsPunjabCoperateSociety.DTOs;

public sealed class SocietySummaryDto
{
    public Guid SocietyId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
