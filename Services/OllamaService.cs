using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace OllamaRAG.Services;

/// <summary>
/// Ollama REST API 클라이언트
/// 로컬(localhost:11434) 또는 원격 Ollama 서버에 접속
/// </summary>
public class OllamaService
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;

    public OllamaService(string baseUrl = "")
    {
        _baseUrl = string.IsNullOrWhiteSpace(baseUrl)
            ? "http://localhost:11434"
            : baseUrl.TrimEnd('/');

        _http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
    }

    /// <summary>설치된 모델 목록 조회 (GET /api/tags)</summary>
    public async Task<List<string>> GetModelsAsync()
    {
        try
        {
            var resp = await _http.GetFromJsonAsync<OllamaTagsResponse>($"{_baseUrl}/api/tags");
            return resp?.Models?.Select(m => m.Name).ToList() ?? [];
        }
        catch { return []; }
    }

    /// <summary>텍스트 임베딩 벡터 생성 (POST /api/embeddings)</summary>
    public async Task<float[]> GetEmbeddingAsync(string model, string text)
    {
        var payload = new { model, prompt = text };
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/embeddings", payload);
        resp.EnsureSuccessStatusCode();
        var result = await resp.Content.ReadFromJsonAsync<OllamaEmbeddingResponse>();
        return result?.Embedding ?? [];
    }

    /// <summary>텍스트 생성 (POST /api/generate)</summary>
    public async Task<string> GenerateAsync(string model, string prompt)
    {
        var payload = new { model, prompt, stream = false };
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/generate", payload);
        resp.EnsureSuccessStatusCode();
        var result = await resp.Content.ReadFromJsonAsync<OllamaGenerateResponse>();
        return result?.Response ?? "";
    }
}

// JSON 응답 매핑용 레코드
file record OllamaTagsResponse(
    [property: JsonPropertyName("models")] List<OllamaModel>? Models);

file record OllamaModel(
    [property: JsonPropertyName("name")] string Name);

file record OllamaEmbeddingResponse(
    [property: JsonPropertyName("embedding")] float[]? Embedding);

file record OllamaGenerateResponse(
    [property: JsonPropertyName("response")] string? Response);
