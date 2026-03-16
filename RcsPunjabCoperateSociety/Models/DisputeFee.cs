using System;

namespace RcsPunjabCoperateSociety.Models
{
    public class DisputeFee
    {
        public Guid FeeId { get; set; }
        public Guid CaseId { get; set; }
        public decimal CalculatedAmount { get; set; }
        public string? TransactionId { get; set; }
        public string PaymentStatus { get; set; } = "PENDING";
        public string? GwTransactionId { get; set; }
        public DateTime? PaymentDate { get; set; }
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
        public Guid CreatedBy { get; set; }
    }
}
