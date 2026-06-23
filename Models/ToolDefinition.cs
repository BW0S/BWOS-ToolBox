using System.Text.Json.Serialization;

namespace BWOSToolbox.Models;

public sealed class ToolDefinition
{
    [JsonPropertyName("file")]
    public string File { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("category")]
    public string Category { get; set; } = "Tüm Araçlar";

    [JsonPropertyName("adminRecommended")]
    public bool AdminRecommended { get; set; }

    [JsonPropertyName("runInVisibleConsole")]
    public bool RunInVisibleConsole { get; set; }
}


