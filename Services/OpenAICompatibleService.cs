using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace OllamaRAG.Services;

/// <summary>
/// LM Studio / Jan 등 OpenAI 호환 API 클라이언트
/// </summary>
public class OpenAICompatibleService
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;

    public OpenAICompatibleService(string baseUrl)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "not-needed");
    }

    /// <summary>설치된 모델 목록 조회 (GET /models)</summary>
    public async Task<List<string>> GetModelsAsync()
    {
        try
        {
            var resp = await _http.GetFromJsonAsync<OpenAIModelsResponse>($"{_baseUrl}/models");
            return resp?.Data?.Select(m => m.Id).ToList() ?? [];
        }
        catch { return []; }
    }

    /// <summary>채팅 완성 요청 (POST /chat/completions)</summary>
    public async Task<string> ChatAsync(string model, string systemPrompt, string userPrompt)
    {
        var payload = new
        {
            model,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user",   content = userPrompt   }
            }
        };
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/chat/completions", payload);
        resp.EnsureSuccessStatusCode();
        var result = await resp.Content.ReadFromJsonAsync<OpenAIChatResponse>();
        return result?.Choices?[0].Message.Content ?? "";
    }
}

file record OpenAIModelsResponse(
    [property: JsonPropertyName("data")] List<OpenAIModel>? Data);

file record OpenAIModel(
    [property: JsonPropertyName("id")] string Id);

file record OpenAIChatResponse(
    [property: JsonPropertyName("choices")] List<OpenAIChoice>? Choices);

file record OpenAIChoice(
    [property: JsonPropertyName("message")] OpenAIMessage Message);

file record OpenAIMessage(
    [property: JsonPropertyName("content")] string Content);
