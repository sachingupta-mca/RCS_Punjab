using System;
using RcsPunjabCoperateSociety.Enums;

namespace RcsPunjabCoperateSociety.DTOs
{
    public class PaymentInitiateRequestDto
    {
        public Guid UserId { get; set; }
        public decimal Amount { get; set; }
        public string OrderId { get; set; }
        public string PaymentMethod { get; set; } = "NetBanking"; // Default or dynamic
        public PaymentGateway Gateway { get; set; } = PaymentGateway.SBIEpay;
        public long SocietyID { get; set; } // Required by PaymentGatewayService
        // Helper properties, might not be sent to gateway depending on contract, but good to have
        public string? Currency { get; set; } = "INR";
    }

    public class PaymentInitiateResponseDto
    {
        public string Gateway { get; set; }
        public string TransactionId { get; set; }
        public string RedirectUrl { get; set; }
    }
}
