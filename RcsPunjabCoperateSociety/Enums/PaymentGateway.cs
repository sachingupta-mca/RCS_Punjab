using System.Text.Json.Serialization;

namespace RcsPunjabCoperateSociety.Enums
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PaymentGateway
    {
        Razorpay,
        SBIEpay
    }
}
