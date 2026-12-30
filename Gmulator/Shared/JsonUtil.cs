using System.Text.Json;
using System.Text.Json.Serialization;

namespace Gmulator;

public static partial class JsonUtil
{
    public record GameConfig(int AB);

    [JsonSourceGenerationOptions(WriteIndented = true)]
    [JsonSerializable(typeof(List<Config>))]
    [JsonSerializable(typeof(List<Breakpoint>))]
    [JsonSerializable(typeof(IEnumerable<Breakpoint>))]
    [JsonSerializable(typeof(List<Cheat>))]
    [JsonSerializable(typeof(GameConfig))]
    [JsonSerializable(typeof(JsonElement))]
    public partial class GEmuJsonContext : JsonSerializerContext
    {
    }
}
