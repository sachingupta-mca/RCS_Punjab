using PaymentGatewayService.Models;

namespace PaymentGatewayService.Interface
{
    public interface IPaymentRepository
    {
        Task InsertPaymentLogAsync(PaymentLog log);
        Task UpdatePaymentStatusAsync(PaymentLogUpdate log);
        Task<List<PaymentLog>> GetPaymentsDetails(Guid guidUserId);
    }
}
