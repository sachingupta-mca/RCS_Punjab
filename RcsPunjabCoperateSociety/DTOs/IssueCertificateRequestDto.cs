using System;
using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

public sealed class IssueCertificateRequestDto
{
    [Required(ErrorMessage = "Registration date is required.")]
    public DateTime RegistrationDate { get; set; }

    [Required(ErrorMessage = "Certificate number is required.")]
    [StringLength(100, ErrorMessage = "Certificate number cannot exceed 100 characters.")]
    public string CertificateNumber { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Certificate path cannot exceed 500 characters.")]
    public string? CertificatePath { get; set; }

    public DateTime? CertificateIssuedOn { get; set; }
}
