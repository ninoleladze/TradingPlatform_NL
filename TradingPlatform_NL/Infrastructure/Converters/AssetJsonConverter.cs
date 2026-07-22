using System.Text.Json;
using System.Text.Json.Serialization;
using TradingPlatform.Models;

namespace TradingPlatform.Infrastructure.Converters;

public class AssetJsonConverter : JsonConverter<Asset>
{
    public override Asset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var doc  = JsonDocument.ParseValue(ref reader);
        var root       = doc.RootElement;
        var typeStr    = ReadStringProperty(root, "AssetType") ?? "Stock";
        var baseOpts   = UserJsonConverter.BuildOptions();

        return typeStr switch
        {
            "Stock"     => JsonSerializer.Deserialize<Stock>(root.GetRawText(), baseOpts),
            "Crypto"    => JsonSerializer.Deserialize<Crypto>(root.GetRawText(), baseOpts),
            "Bond"      => JsonSerializer.Deserialize<Bond>(root.GetRawText(), baseOpts),
            "Commodity" => JsonSerializer.Deserialize<Commodity>(root.GetRawText(), baseOpts),
            _           => JsonSerializer.Deserialize<Stock>(root.GetRawText(), baseOpts)
        };
    }

    public override void Write(Utf8JsonWriter writer, Asset value, JsonSerializerOptions options)
    {
        var opts = UserJsonConverter.BuildOptions();
        switch (value)
        {
            case Stock     s:  JsonSerializer.Serialize(writer, s,  opts); break;
            case Crypto    c:  JsonSerializer.Serialize(writer, c,  opts); break;
            case Bond      b:  JsonSerializer.Serialize(writer, b,  opts); break;
            case Commodity co: JsonSerializer.Serialize(writer, co, opts); break;
            default:           JsonSerializer.Serialize(writer, value, opts); break;
        }
    }

    private static string? ReadStringProperty(JsonElement el, string name)
    {
        if (el.TryGetProperty(name, out var p))          return p.GetString();
        if (el.TryGetProperty(name.ToLower(), out var q)) return q.GetString();
        return null;
    }
}
