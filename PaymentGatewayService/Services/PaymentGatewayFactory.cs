using PaymentGatewayService.Enums;
using PaymentGatewayService.Interface;

namespace PaymentGatewayService.Services;

public interface IPaymentGatewayFactory
{
    IPaymentGateway Get(PaymentGateway gateway);
}

public class PaymentGatewayFactory : IPaymentGatewayFactory
{
    private readonly IServiceProvider _sp;

    public PaymentGatewayFactory(IServiceProvider sp)
    {
        _sp = sp;
    }

    public IPaymentGateway Get(PaymentGateway gateway)
    {
        return gateway switch
        {
            PaymentGateway.Razorpay => _sp.GetRequiredService<RazorpayGateway>(),
            PaymentGateway.SBIEpay => _sp.GetRequiredService<SbiepayGateway>(),
            _ => throw new NotSupportedException($"Unsupported gateway: {gateway}")
        };
    }
}