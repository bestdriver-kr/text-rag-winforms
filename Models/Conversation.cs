using System.Text.Json;
using System.Text.Json.Serialization;

namespace OllamaRAG.Models;

public class ChatMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = "";          // "user" | "assistant"

    [JsonPropertyName("content")]
    public string Content { get; set; } = "";

    [JsonPropertyName("sources")]
    public List<string> Sources { get; set; } = [];
}

public class Conversation
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [JsonPropertyName("title")]
    public string Title { get; set; } = "새 대화";

    [JsonPropertyName("messages")]
    public List<ChatMessage> Messages { get; set; } = [];

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    private static readonly string ConvPath =
        Path.Combine(AppContext.BaseDirectory, "conversations.json");

    public static List<Conversation> LoadAll()
    {
        if (!File.Exists(ConvPath)) return [];
        try
        {
            var json = File.ReadAllText(ConvPath, System.Text.Encoding.UTF8);
            return JsonSerializer.Deserialize<List<Conversation>>(json) ?? [];
        }
        catch { return []; }
    }

    public static void SaveAll(List<Conversation> conversations)
    {
        var json = JsonSerializer.Serialize(conversations,
            new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConvPath, json, System.Text.Encoding.UTF8);
    }
}
