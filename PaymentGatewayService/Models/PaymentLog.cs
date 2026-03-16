namespace PaymentGatewayService.Models
{
    public class PaymentLog
    {
        public Guid PaymentId { get; set; }
        public string OrderId { get; set; }
        public Guid UserId { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public string? TransactionId { get; set; }
        public string PaymentGateway { get; set; }
        public string Currency { get; set; }
        public DateTime PaymentDate { get; set; }
        public string PaymentStatus { get; set; }
        public DateTime CreatedDate { get; set; }
        public long SocietyID { get; set; }
    }
}
