namespace RcsPunjabCoperateSociety.DTOs
{
    public class AuditFeeTaskDto
    {
        public long AuditId { get; set; }
        public string? FinancialYear { get; set; }
        public decimal FeeAmount { get; set; }
        public string? PaymentStatus { get; set; }
    }
    public class InitiateAuditFeePaymentDto
    {
        public long UserSoceityId { get; set; }
        public long AuditId { get; set; }
        public string? FinancialYear { get; set; }
    }
    public class AuditFeePaymentCallbackDto
    {
        public long PaymentId { get; set; }
        public string? TransactionId { get; set; }
        public string? PaymentStatus { get; set; }
        public string? PaymentReference { get; set; }
    }
    public class AuditFeeReceiptDto
    {
        public string? ReceiptNo { get; set; }
        public decimal FeeAmount { get; set; }
        public DateTime PaidOn { get; set; }
        public string? FinancialYear { get; set; }
    }

}
