using System.Text.Json.Serialization;

namespace RcsPunjabCoperateSociety.Enums
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CourtLevel
    {
        AR,
        DR,
        JR,
        RCS,
        ACS
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DisputeCategory
    {
        New,
        Review
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DisputeType
    {
        Monetary,
        Election,
        Management,
        Other
    }
}
