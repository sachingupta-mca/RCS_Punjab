using PaymentGatewayService.Models;

namespace PaymentGatewayService.Interface
{
    public interface IPaymentGateway
    {
        Task<object> CreatePayment(PaymentRequest request);
        Task<bool> VerifyPayment(object verifyPayload);
        
    }
}
