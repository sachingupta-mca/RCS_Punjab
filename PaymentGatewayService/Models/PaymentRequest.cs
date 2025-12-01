using PaymentGatewayService.Enums;

namespace PaymentGatewayService.Models
{
    public class PaymentRequest
    {
        public int Amount { get; set; }
        public string OrderId { get; set; }
        public PaymentGateway Gateway { get; set; }
    }

}
