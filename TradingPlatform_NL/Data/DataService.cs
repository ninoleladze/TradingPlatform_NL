using System.Text.Json;
using System.Text.Json.Serialization;
using TradingPlatform.Infrastructure.Converters;
using TradingPlatform.Services;

namespace TradingPlatform.Data;

public static class DataService
{
    private static readonly string DataFolder = "Data";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(), new AssetJsonConverter(), new UserJsonConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public static List<T> Load<T>(string filename)
    {
        Directory.CreateDirectory(DataFolder);
        var path = Path.Combine(DataFolder, filename);
        if (!File.Exists(path)) return [];
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<T>>(json, Options) ?? [];
        }
        catch (Exception ex)
        {
            LoggerService.Error($"Failed to load {filename}: {ex.Message}");
            return [];
        }
    }

    public static void Save<T>(string filename, List<T> data)
    {
        Directory.CreateDirectory(DataFolder);
        var path = Path.Combine(DataFolder, filename);
        try
        {
            var json = JsonSerializer.Serialize(data, Options);
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            LoggerService.Error($"Failed to save {filename}: {ex.Message}");
        }
    }

    public static T? LoadSingle<T>(string filename)
    {
        Directory.CreateDirectory(DataFolder);
        var path = Path.Combine(DataFolder, filename);
        if (!File.Exists(path)) return default;
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<T>(json, Options);
        }
        catch (Exception ex)
        {
            LoggerService.Error($"Failed to load {filename}: {ex.Message}");
            return default;
        }
    }

    public static void SaveSingle<T>(string filename, T data)
    {
        Directory.CreateDirectory(DataFolder);
        var path = Path.Combine(DataFolder, filename);
        try
        {
            var json = JsonSerializer.Serialize(data, Options);
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            LoggerService.Error($"Failed to save {filename}: {ex.Message}");
        }
    }
}
