namespace RcsPunjabCoperateSociety.Models
{
    public class AuditFeeMaster
    {
        public long FeeId { get; set; }
        public long SocietyTypeId { get; set; }
        public decimal? MinTurnover { get; set; }
        public decimal? MaxTurnover { get; set; }
        public decimal FeeAmount { get; set; }
        public bool IsActive { get; set; }
    }
    public class AuditFeePayment
    {
        public long PaymentId { get; set; }
        public Guid SocietyId { get; set; }
        public long AuditId { get; set; }
        public string FinancialYear { get; set; }
        public decimal FeeAmount { get; set; }
        public string PaymentStatus { get; set; } // PENDING / PAID / FAILED
        public string? TransactionId { get; set; }
        public string? PaymentReference { get; set; }
        public string? ReceiptNo { get; set; }
        public DateTime? PaidOn { get; set; }
    }
}
