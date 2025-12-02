using PaymentGatewayService.Enums;

namespace PaymentGatewayService.Models
{
    public class PaymentRequest
    {
        public string OrderId { get; set; }
        public Guid UserId { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public PaymentGateway Gateway { get; set; }
    }
}
