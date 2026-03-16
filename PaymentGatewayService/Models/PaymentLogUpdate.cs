namespace PaymentGatewayService.Models
{
    public class PaymentLogUpdate
    {
        public string TransactionId { get; set; }
        public string Status { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
