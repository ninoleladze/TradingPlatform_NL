using System.Text.Json;
using System.Text.Json.Serialization;
using TradingPlatform.Models;

namespace TradingPlatform.Infrastructure.Converters;

public class UserJsonConverter : JsonConverter<User>
{
    public override User? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var doc  = JsonDocument.ParseValue(ref reader);
        var root       = doc.RootElement;
        var roleStr    = ReadStringProperty(root, "Role") ?? "Trader";
        var baseOpts   = BuildOptions();

        return roleStr switch
        {
            "Admin"    => JsonSerializer.Deserialize<Admin>(root.GetRawText(), baseOpts),
            "Investor" => JsonSerializer.Deserialize<Investor>(root.GetRawText(), baseOpts),
            _          => JsonSerializer.Deserialize<Trader>(root.GetRawText(), baseOpts)
        };
    }

    public override void Write(Utf8JsonWriter writer, User value, JsonSerializerOptions options)
    {
        var opts = BuildOptions();
        switch (value)
        {
            case Admin    a: JsonSerializer.Serialize(writer, a, opts); break;
            case Trader   t: JsonSerializer.Serialize(writer, t, opts); break;
            case Investor i: JsonSerializer.Serialize(writer, i, opts); break;
            default:         JsonSerializer.Serialize(writer, value, opts); break;
        }
    }

    private static string? ReadStringProperty(JsonElement el, string name)
    {
        if (el.TryGetProperty(name, out var p))          return p.GetString();
        if (el.TryGetProperty(name.ToLower(), out var q)) return q.GetString();
        return null;
    }

    internal static JsonSerializerOptions BuildOptions() => new()
    {
        WriteIndented            = true,
        PropertyNameCaseInsensitive = true,
        Converters               = { new JsonStringEnumConverter() }
    };
}
