using System.Text.Json.Serialization;

namespace OllamaRAG.Models;

/// <summary>
/// 벡터 DB에 저장되는 단위 - 문서 청크 + 임베딩 벡터
/// </summary>
public class VectorEntry
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("embedding")]
    public float[] Embedding { get; set; } = [];

    [JsonPropertyName("document")]
    public string Document { get; set; } = "";

    [JsonPropertyName("source")]
    public string Source { get; set; } = "";       // 전체 파일 경로

    [JsonPropertyName("filename")]
    public string Filename { get; set; } = "";     // 파일명만

    [JsonPropertyName("file_hash")]
    public string FileHash { get; set; } = "";     // MD5 해시 (변경 감지용)

    [JsonPropertyName("chunk_index")]
    public int ChunkIndex { get; set; }            // 파일 내 청크 순서
}
