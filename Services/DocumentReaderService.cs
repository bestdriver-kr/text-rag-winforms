using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace OllamaRAG.Services;

/// <summary>
/// txt / docx / rtf 파일에서 순수 텍스트를 추출하는 서비스
/// </summary>
public static class DocumentReaderService
{
    public static readonly string[] SupportedExtensions = [".txt", ".docx", ".rtf"];

    /// <summary>확장자에 따라 자동으로 적절한 리더를 선택</summary>
    public static string ReadFile(string path) =>
        Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".txt"  => ReadTxt(path),
            ".docx" => ReadDocx(path),
            ".rtf"  => ReadRtf(path),
            var ext => throw new NotSupportedException($"지원하지 않는 파일 형식: {ext}")
        };

    // ── txt ─────────────────────────────────────────────────────────────────
    private static string ReadTxt(string path)
    {
        // 인코딩을 순서대로 시도 (한국어 파일 대응)
        foreach (var enc in new[] { "utf-8", "euc-kr", "cp949" })
        {
            try
            {
                return File.ReadAllText(path, Encoding.GetEncoding(enc));
            }
            catch (DecoderFallbackException) { }
        }
        return File.ReadAllText(path, Encoding.UTF8);
    }

    // ── docx ────────────────────────────────────────────────────────────────
    private static string ReadDocx(string path)
    {
        using var doc = WordprocessingDocument.Open(path, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        if (body is null) return "";

        return string.Join("\n",
            body.Descendants<Paragraph>()
                .Select(p => p.InnerText)
                .Where(t => !string.IsNullOrWhiteSpace(t)));
    }

    // ── rtf (워드패드) ───────────────────────────────────────────────────────
    private static string ReadRtf(string path)
    {
        // RichTextBox가 RTF 파싱을 지원하므로 이를 활용
        // STA 스레드에서 실행해야 WinForms 컨트롤 생성 가능
        string result = "";
        var thread = new Thread(() =>
        {
            var rtb = new RichTextBox();
            rtb.LoadFile(path, RichTextBoxStreamType.RichText);
            result = rtb.Text;
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return result;
    }

    // ── 청킹 ────────────────────────────────────────────────────────────────
    /// <summary>
    /// 긴 텍스트를 size 글자씩 overlap만큼 겹치도록 청크로 분할
    /// RAG에서 임베딩 단위로 사용
    /// </summary>
    public static List<string> Chunk(string text, int size = 500, int overlap = 100)
    {
        var chunks = new List<string>();
        int start = 0;
        while (start < text.Length)
        {
            int len = Math.Min(size, text.Length - start);
            chunks.Add(text.Substring(start, len));
            start += size - overlap;
        }
        return chunks;
    }
}
