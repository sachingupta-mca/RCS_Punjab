using System;

namespace RcsPunjabCoperateSociety.Models;

/// <summary>
/// Two-phase payment tracking: processing fee (Rs 600) first, registration fee after DR approval.
/// </summary>
public class ApplicationPaymentLog
{
    public Guid PaymentId { get; set; }
    public Guid ApplicationId { get; set; }

    /// <summary>PROCESSING_FEE or REGISTRATION_FEE</summary>
    public string PaymentType { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    /// <summary>PENDING | SUCCESS | FAILED | CANCELLED</summary>
    public string PaymentStatus { get; set; } = "PENDING";

    public string? PaymentMethod { get; set; }
    public string? TransactionId { get; set; }
    public string? Gateway { get; set; }
    public string? GatewayOrderId { get; set; }
    public string? GatewayResponse { get; set; }

    public DateTime InitiatedOn { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedOn { get; set; }
    public Guid? InitiatedBy { get; set; }
    public string? Remarks { get; set; }
}

public static class PaymentTypes
{
    public const string ProcessingFee = "PROCESSING_FEE";
    public const string RegistrationFee = "REGISTRATION_FEE";
}

public static class PaymentStatuses
{
    public const string Pending = "PENDING";
    public const string Success = "SUCCESS";
    public const string Failed = "FAILED";
    public const string Cancelled = "CANCELLED";
}
