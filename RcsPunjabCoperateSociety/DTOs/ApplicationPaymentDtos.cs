using System;
using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

/// <summary>
/// Request to initiate/record a processing or registration fee payment.
/// </summary>
public class InitiatePaymentRequestDto
{
    [Required]
    public Guid ApplicationId { get; set; }

    /// <summary>PROCESSING_FEE or REGISTRATION_FEE</summary>
    [Required]
    public string PaymentType { get; set; } = string.Empty;

    [Required]
    public Guid InitiatedByUserId { get; set; }

    /// <summary>ONLINE | OFFLINE | CHALLAN</summary>
    public string? PaymentMethod { get; set; }

    public string? Gateway { get; set; }
    public string? GatewayOrderId { get; set; }
}

/// <summary>
/// Called by the payment gateway callback or frontend to confirm a completed payment.
/// </summary>
public class ConfirmPaymentRequestDto
{
    [Required]
    public Guid ApplicationId { get; set; }

    [Required]
    public string PaymentType { get; set; } = string.Empty;

    [Required]
    public string TransactionId { get; set; } = string.Empty;

    public string? GatewayResponse { get; set; }

    [Required]
    public Guid ConfirmedByUserId { get; set; }
}

/// <summary>
/// Response DTO for payment status queries.
/// </summary>
public class PaymentStatusDto
{
    public Guid PaymentId { get; set; }
    public Guid ApplicationId { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string? PaymentMethod { get; set; }
    public string? TransactionId { get; set; }
    public string? Gateway { get; set; }
    public DateTime InitiatedOn { get; set; }
    public DateTime? CompletedOn { get; set; }
    public bool IsPaid => PaymentStatus == "SUCCESS";
}

/// <summary>
/// Aggregated payment summary for an application.
/// </summary>
public class ApplicationPaymentSummaryDto
{
    public bool ProcessingFeePaid { get; set; }
    public decimal ProcessingFeeAmount { get; set; } = 600;
    public string? ProcessingFeeTransactionId { get; set; }

    public bool RegistrationFeePaid { get; set; }
    public decimal RegistrationFeeAmount { get; set; }
    public string? RegistrationFeeTransactionId { get; set; }

    /// <summary>True when DR has approved and registration fee payment is unlocked.</summary>
    public bool RegistrationFeeUnlocked { get; set; }
}
