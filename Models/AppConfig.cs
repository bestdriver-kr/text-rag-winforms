using System.Text.Json;
using System.Text.Json.Serialization;

namespace OllamaRAG.Models;

public class AppConfig
{
    [JsonPropertyName("folder")]
    public string Folder { get; set; } = "";

    [JsonPropertyName("model")]
    public string Model { get; set; } = "gemma3:4b";

    [JsonPropertyName("provider")]
    public string Provider { get; set; } = "Ollama";

    [JsonPropertyName("base_url")]
    public string BaseUrl { get; set; } = "";

    // 지원 제공자 및 기본 URL
    public static readonly Dictionary<string, string> Providers = new()
    {
        ["Ollama"]    = "http://localhost:11434",
        ["LM Studio"] = "http://localhost:1234/v1",
        ["Jan"]       = "http://localhost:1337/v1",
        ["직접 입력"] = "",
    };

    private static readonly string ConfigPath =
        Path.Combine(AppContext.BaseDirectory, "config.json");

    public static AppConfig Load()
    {
        if (!File.Exists(ConfigPath)) return new AppConfig();
        try
        {
            var json = File.ReadAllText(ConfigPath, System.Text.Encoding.UTF8);
            return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
        }
        catch { return new AppConfig(); }
    }

    public void Save()
    {
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConfigPath, json, System.Text.Encoding.UTF8);
    }

    /// <summary>현재 제공자의 실제 접속 URL 반환</summary>
    public string GetEffectiveUrl() =>
        string.IsNullOrWhiteSpace(BaseUrl)
            ? Providers.GetValueOrDefault(Provider, "")
            : BaseUrl;
}
