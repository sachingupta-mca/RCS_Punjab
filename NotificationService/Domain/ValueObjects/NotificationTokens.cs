using System.Text.Json;

namespace NotificationService.Domain.ValueObjects;

public readonly struct NotificationTokens
{
    private NotificationTokens(string rawJson)
    {
        RawJson = rawJson;
    }

    public string RawJson { get; }

    public static NotificationTokens Empty => new("{}");

    public static NotificationTokens FromDictionary(Dictionary<string, string> tokens)
    {
        var json = JsonSerializer.Serialize(tokens);
        return new NotificationTokens(json);
    }

    public static NotificationTokens FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Empty;
        }

        return new NotificationTokens(json);
    }

    public Dictionary<string, string> ToDictionary()
    {
        return string.IsNullOrWhiteSpace(RawJson)
            ? new Dictionary<string, string>()
            : JsonSerializer.Deserialize<Dictionary<string, string>>(RawJson) ?? new Dictionary<string, string>();
    }

    public override string ToString() => RawJson;
}
