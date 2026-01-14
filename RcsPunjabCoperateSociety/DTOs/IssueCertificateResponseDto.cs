using System;

namespace RcsPunjabCoperateSociety.DTOs;

public sealed class IssueCertificateResponseDto
{
    public Guid SocietyId { get; set; }
    public Guid ApplicationId { get; set; }
    public string SocietyName { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public DateTime RegistrationDate { get; set; }
    public string CertificateNumber { get; set; } = string.Empty;
    public string? CertificatePath { get; set; }
    public DateTime? CertificateIssuedOn { get; set; }
    public string Message { get; set; } = string.Empty;
}
