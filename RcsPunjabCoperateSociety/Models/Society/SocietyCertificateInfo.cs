using System;

namespace RcsPunjabCoperateSociety.Models.Societies;

public sealed record SocietyCertificateInfo(
    string? CertificateNumber,
    string? CertificatePath,
    DateTime? CertificateIssuedOn,
    Guid? CertificateIssuedBy);
