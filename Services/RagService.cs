using OllamaRAG.Models;

namespace OllamaRAG.Services;

/// <summary>
/// RAG 핵심 로직 - 문서 인덱싱 및 질문 응답
/// </summary>
public class RagService
{
    private const string EmbedModel = "nomic-embed-text";

    private readonly VectorStoreService _vectorStore = new();

    // ── 인덱싱 ──────────────────────────────────────────────────────────────
    /// <summary>
    /// 지정 폴더의 모든 문서를 청킹 → 임베딩 → 벡터 스토어 저장
    /// </summary>
    public async Task<(int Added, int Skipped, int Errors)> IndexFolderAsync(
        string folder,
        string ollamaUrl,
        Action<string>? log = null,
        bool force = false)
    {
        var ollama = new OllamaService(ollamaUrl);
        var existingHashes = force ? (HashSet<string>)[] : _vectorStore.GetExistingHashes();

        // 하위 폴더 포함 지원 파일 전체 수집
        var files = DocumentReaderService.SupportedExtensions
            .SelectMany(ext => Directory.GetFiles(folder, $"*{ext}", SearchOption.AllDirectories))
            .ToList();

        if (files.Count == 0)
        {
            log?.Invoke("지원 파일(.txt .docx .rtf)이 없습니다.");
            return (0, 0, 0);
        }

        int added = 0, skipped = 0, errors = 0;

        foreach (var file in files)
        {
            var fname = Path.GetFileName(file);
            var hash  = VectorStoreService.ComputeFileHash(file);

            if (!force && existingHashes.Contains(hash))
            {
                log?.Invoke($"  변경 없음: {fname}");
                skipped++;
                continue;
            }

            try
            {
                var text = DocumentReaderService.ReadFile(file);
                if (string.IsNullOrWhiteSpace(text))
                {
                    log?.Invoke($"  [건너뜀] {fname}: 내용 없음");
                    continue;
                }

                // 기존 데이터 삭제 후 재인덱싱
                _vectorStore.DeleteBySource(file);
                var chunks = DocumentReaderService.Chunk(text);

                for (int i = 0; i < chunks.Count; i++)
                {
                    if (string.IsNullOrWhiteSpace(chunks[i])) continue;

                    var emb = await ollama.GetEmbeddingAsync(EmbedModel, chunks[i]);
                    _vectorStore.Add(new VectorEntry
                    {
                        Id         = $"{hash}_{i}",
                        Embedding  = emb,
                        Document   = chunks[i],
                        Source     = file,
                        Filename   = fname,
                        FileHash   = hash,
                        ChunkIndex = i
                    });
                    added++;
                }
                log?.Invoke($"  완료: {fname}");
            }
            catch (Exception ex)
            {
                log?.Invoke($"  [오류] {fname}: {ex.Message}");
                errors++;
            }
        }

        _vectorStore.Save();
        return (added, skipped, errors);
    }

    // ── 질의응답 ─────────────────────────────────────────────────────────────
    /// <summary>
    /// 인덱싱된 전체 문서를 컨텍스트로 LLM에 질문
    /// </summary>
    public async Task<(string Answer, List<string> Sources)> QueryAsync(
        string question,
        string model,
        string provider,
        string baseUrl)
    {
        if (_vectorStore.Count == 0)
            return ("인덱싱된 문서가 없습니다. 설정 → 인덱싱을 먼저 실행하세요.", []);

        // 전체 문서를 파일별로 청크 순서대로 재구성
        var fileGroups = _vectorStore.GetAll()
            .GroupBy(e => e.Filename)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(e => e.ChunkIndex).Select(e => e.Document).ToList());

        var ctxParts = fileGroups
            .Select(kv => $"[파일: {kv.Key}]\n{string.Join("\n", kv.Value)}")
            .ToList();

        var sources = fileGroups.Keys.ToList();

        var prompt = $"""
            당신은 아래 제공된 문서 내용만을 기반으로 답변하는 AI입니다.
            절대로 문서에 없는 내용을 추측하거나 일반 지식으로 답변하지 마세요.
            문서에서 답을 찾을 수 없으면 반드시 '제공된 문서에서 해당 내용을 찾을 수 없습니다.'라고만 답하세요.

            === 참조 문서 전체 ===

            {string.Join("\n\n---\n\n", ctxParts)}

            === 참조 문서 끝 ===

            위 문서 내용만 참고하여 아래 질문에 한국어로 상세하게 답변하세요.
            파일명이나 출처는 언급하지 말고 내용만 답변하세요.

            질문: {question}

            답변:
            """;

        try
        {
            string answer;

            if (provider == "Ollama")
            {
                var svc = new OllamaService(baseUrl);
                answer = await svc.GenerateAsync(model, prompt);
            }
            else
            {
                var url = string.IsNullOrWhiteSpace(baseUrl)
                    ? AppConfig.Providers.GetValueOrDefault(provider, "")
                    : baseUrl;
                var svc = new OpenAICompatibleService(url);
                const string system =
                    "당신은 제공된 문서 내용만을 기반으로 답변하는 AI입니다. " +
                    "문서에 없는 내용은 절대 추측하거나 일반 지식으로 답변하지 마세요.";
                answer = await svc.ChatAsync(model, system, prompt);
            }

            return (answer, sources);
        }
        catch (Exception ex)
        {
            return ($"LLM 오류 ({provider}): {ex.Message}", []);
        }
    }
}
