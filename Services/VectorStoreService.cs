using System.Security.Cryptography;
using System.Text.Json;
using OllamaRAG.Models;

namespace OllamaRAG.Services;

/// <summary>
/// JSON 파일 기반 벡터 스토어
/// Cosine Similarity로 유사도 검색 수행 (ChromaDB 대신 사용)
/// </summary>
public class VectorStoreService
{
    private readonly string _dbPath;
    private List<VectorEntry> _entries = [];

    public int Count => _entries.Count;

    public VectorStoreService()
    {
        _dbPath = Path.Combine(AppContext.BaseDirectory, "vector_store.json");
        Load();
    }

    // ── 영속성 ──────────────────────────────────────────────────────────────
    public void Load()
    {
        if (!File.Exists(_dbPath)) return;
        try
        {
            var json = File.ReadAllText(_dbPath, System.Text.Encoding.UTF8);
            _entries = JsonSerializer.Deserialize<List<VectorEntry>>(json) ?? [];
        }
        catch { _entries = []; }
    }

    public void Save()
    {
        var json = JsonSerializer.Serialize(_entries,
            new JsonSerializerOptions { WriteIndented = false });
        File.WriteAllText(_dbPath, json, System.Text.Encoding.UTF8);
    }

    public void Clear() { _entries.Clear(); Save(); }

    // ── CRUD ────────────────────────────────────────────────────────────────
    public void Add(VectorEntry entry) => _entries.Add(entry);

    public void DeleteBySource(string sourcePath) =>
        _entries.RemoveAll(e => e.Source == sourcePath);

    public HashSet<string> GetExistingHashes() =>
        _entries.Select(e => e.FileHash).ToHashSet();

    public List<VectorEntry> GetAll() => _entries;

    // ── 유사도 검색 ─────────────────────────────────────────────────────────
    public List<(VectorEntry Entry, float Score)> Query(float[] queryEmbedding, int topK) =>
        _entries
            .Select(e => (e, CosineSimilarity(e.Embedding, queryEmbedding)))
            .OrderByDescending(x => x.Item2)
            .Take(topK)
            .ToList();

    // ── 유틸리티 ────────────────────────────────────────────────────────────
    /// <summary>파일 변경 감지를 위한 MD5 해시 계산</summary>
    public static string ComputeFileHash(string filePath)
    {
        using var md5 = MD5.Create();
        using var stream = File.OpenRead(filePath);
        var hash = md5.ComputeHash(stream);
        return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
    }

    /// <summary>
    /// 코사인 유사도 계산 [-1, 1] 범위 반환
    /// 값이 1에 가까울수록 두 벡터가 유사
    /// </summary>
    private static float CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length || a.Length == 0) return 0f;

        float dot = 0f, normA = 0f, normB = 0f;
        for (int i = 0; i < a.Length; i++)
        {
            dot   += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }
        float denom = MathF.Sqrt(normA) * MathF.Sqrt(normB);
        return denom == 0f ? 0f : dot / denom;
    }
}
