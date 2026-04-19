using OllamaRAG.Models;
using OllamaRAG.Services;

namespace OllamaRAG.Forms;

/// <summary>
/// 설정 다이얼로그 - 폴더 선택, 모델/프로바이더 설정, 인덱싱 실행
/// </summary>
public class SettingsForm : Form
{
    private readonly AppConfig  _config;
    private readonly RagService _rag;

    private TextBox   _folderBox  = null!;
    private ComboBox  _providerCb = null!;
    private TextBox   _urlBox     = null!;
    private ComboBox  _modelCb    = null!;
    private RichTextBox _logBox   = null!;
    private Button    _indexBtn   = null!;

    public SettingsForm(AppConfig config, RagService rag)
    {
        _config = config;
        _rag    = rag;

        Text            = "설정";
        Size            = new Size(580, 640);
        MinimumSize     = new Size(480, 560);
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition   = FormStartPosition.CenterParent;
        BackColor       = Theme.Main;
        ForeColor       = Theme.Text;

        BuildUI();
    }

    private void BuildUI()
    {
        var scroll = new Panel
        {
            Dock       = DockStyle.Fill,
            AutoScroll = true,
            Padding    = new Padding(20, 16, 20, 16),
            BackColor  = Theme.Main,
        };
        Controls.Add(scroll);

        var body = new FlowLayoutPanel
        {
            Dock          = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            WrapContents  = false,
            AutoSize      = true,
            BackColor     = Theme.Main,
            Padding       = new Padding(0),
        };
        scroll.Controls.Add(body);

        // ── 폴더 ─────────────────────────────────────────────────────────────
        AddSection(body, "문서 폴더");
        var folderRow = new FlowLayoutPanel
        {
            Width         = 520,
            Height        = 34,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents  = false,
            BackColor     = Theme.Main,
            Margin        = new Padding(0, 0, 0, 12),
        };
        _folderBox = new TextBox
        {
            Text       = _config.Folder,
            Width      = 400,
            Height     = 28,
            BackColor  = Theme.InputBg,
            ForeColor  = Theme.Text,
            Font       = Theme.FontNormal,
            BorderStyle= BorderStyle.FixedSingle,
        };
        var browseBtn = new Button { Text = "찾아보기", Width = 90, Height = 28 };
        Theme.ApplyButton(browseBtn, Theme.SidebarBtn, Theme.Text2);
        browseBtn.Click += (_, _) =>
        {
            using var dlg = new FolderBrowserDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK)
                _folderBox.Text = dlg.SelectedPath;
        };
        folderRow.Controls.AddRange([_folderBox, browseBtn]);
        body.Controls.Add(folderRow);

        // ── 제공자 ───────────────────────────────────────────────────────────
        AddSection(body, "AI 제공자");
        _providerCb = new ComboBox
        {
            Width         = 520,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor     = Theme.InputBg,
            ForeColor     = Theme.Text,
            Font          = Theme.FontNormal,
            Margin        = new Padding(0, 0, 0, 8),
        };
        _providerCb.Items.AddRange([.. AppConfig.Providers.Keys]);
        _providerCb.SelectedItem = _config.Provider;
        _providerCb.SelectedIndexChanged += (_, _) => OnProviderChanged();
        body.Controls.Add(_providerCb);

        // ── URL ──────────────────────────────────────────────────────────────
        AddSection(body, "접속 URL");
        _urlBox = new TextBox
        {
            Text       = _config.BaseUrl,
            Width      = 520,
            Height     = 28,
            BackColor  = Theme.InputBg,
            ForeColor  = Theme.Text,
            Font       = Theme.FontNormal,
            BorderStyle= BorderStyle.FixedSingle,
            Margin     = new Padding(0, 0, 0, 4),
        };
        body.Controls.Add(_urlBox);
        body.Controls.Add(new Label
        {
            Text      = "Ollama: http://localhost:11434  |  LM Studio: http://localhost:1234/v1",
            ForeColor = Theme.Text2,
            Font      = Theme.FontSmall,
            Width     = 520,
            Height    = 18,
            BackColor = Theme.Main,
            Margin    = new Padding(0, 0, 0, 12),
        });

        // ── 모델 ─────────────────────────────────────────────────────────────
        AddSection(body, "LLM 모델");
        var modelRow = new FlowLayoutPanel
        {
            Width         = 520,
            Height        = 34,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents  = false,
            BackColor     = Theme.Main,
            Margin        = new Padding(0, 0, 0, 12),
        };
        _modelCb = new ComboBox
        {
            Width         = 380,
            Height        = 28,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor     = Theme.InputBg,
            ForeColor     = Theme.Text,
            Font          = Theme.FontNormal,
        };
        var refreshBtn = new Button { Text = "↺ 새로고침", Width = 110, Height = 28 };
        Theme.ApplyButton(refreshBtn, Theme.SidebarBtn, Theme.Text2);
        refreshBtn.Click += (_, _) => _ = LoadModelsAsync();
        modelRow.Controls.AddRange([_modelCb, refreshBtn]);
        body.Controls.Add(modelRow);

        // ── 구분선 ───────────────────────────────────────────────────────────
        body.Controls.Add(new Panel
        {
            Width     = 520,
            Height    = 1,
            BackColor = Theme.Border,
            Margin    = new Padding(0, 0, 0, 12),
        });

        // ── 인덱싱 ───────────────────────────────────────────────────────────
        AddSection(body, "문서 인덱싱");
        _logBox = new RichTextBox
        {
            Width       = 520,
            Height      = 120,
            BackColor   = Theme.InputBg,
            ForeColor   = Theme.Text2,
            Font        = Theme.FontSmall,
            ReadOnly    = true,
            BorderStyle = BorderStyle.None,
            Margin      = new Padding(0, 0, 0, 8),
        };
        body.Controls.Add(_logBox);

        var btnRow = new FlowLayoutPanel
        {
            Width         = 520,
            Height        = 36,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor     = Theme.Main,
            Margin        = new Padding(0, 0, 0, 16),
        };
        _indexBtn = new Button { Text = "▶  인덱싱 시작", Width = 140, Height = 34 };
        Theme.ApplyButton(_indexBtn);
        _indexBtn.Click += (_, _) => _ = RunIndexAsync();

        var clearBtn = new Button { Text = "DB 초기화", Width = 100, Height = 34 };
        Theme.ApplyButton(clearBtn, Theme.SidebarBtn, Theme.Err);
        clearBtn.Click += OnClearDb;

        btnRow.Controls.AddRange([_indexBtn, clearBtn]);
        body.Controls.Add(btnRow);

        // ── 저장/닫기 ────────────────────────────────────────────────────────
        var bottomSep = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Theme.Border };
        Controls.Add(bottomSep);

        var bottomRow = new FlowLayoutPanel
        {
            Dock          = DockStyle.Bottom,
            Height        = 52,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents  = false,
            BackColor     = Theme.Main,
            Padding       = new Padding(12, 8, 12, 8),
        };
        var saveBtn  = new Button { Text = "저장 후 닫기", Width = 120, Height = 34 };
        var closeBtn = new Button { Text = "닫기",         Width = 80,  Height = 34 };
        Theme.ApplyButton(saveBtn);
        Theme.ApplyButton(closeBtn, Theme.SidebarBtn, Theme.Text);
        saveBtn.Click  += (_, _) => { ApplyConfig(); Close(); };
        closeBtn.Click += (_, _) => Close();
        bottomRow.Controls.AddRange([saveBtn, closeBtn]);
        Controls.Add(bottomRow);

        // 초기 모델 목록 로드
        OnProviderChanged();
    }

    private void AddSection(FlowLayoutPanel parent, string title)
    {
        parent.Controls.Add(new Label
        {
            Text      = title,
            ForeColor = Theme.Text2,
            Font      = Theme.FontSmallB,
            Width     = 520,
            Height    = 22,
            BackColor = Theme.Main,
            Margin    = new Padding(0, 4, 0, 4),
        });
    }

    private void OnProviderChanged()
    {
        var provider = _providerCb.SelectedItem?.ToString() ?? "Ollama";
        if (provider != "직접 입력" && AppConfig.Providers.TryGetValue(provider, out var url))
            _urlBox.Text = url;
        _ = LoadModelsAsync();
    }

    private async Task LoadModelsAsync()
    {
        _modelCb.Items.Clear();
        _modelCb.Items.Add("조회 중…");
        _modelCb.SelectedIndex = 0;
        _modelCb.Enabled = false;

        var provider = _providerCb.SelectedItem?.ToString() ?? "Ollama";
        var url      = _urlBox.Text.Trim();
        if (string.IsNullOrEmpty(url))
            url = AppConfig.Providers.GetValueOrDefault(provider, "");

        List<string> models;
        if (provider == "Ollama")
            models = await new OllamaService(url).GetModelsAsync();
        else
            models = await new OpenAICompatibleService(url).GetModelsAsync();

        if (IsDisposed) return;
        Invoke(() =>
        {
            _modelCb.Items.Clear();
            _modelCb.Enabled = true;
            if (models.Count > 0)
            {
                _modelCb.Items.AddRange([.. models]);
                int idx = models.IndexOf(_config.Model);
                _modelCb.SelectedIndex = idx >= 0 ? idx : 0;
            }
            else
            {
                _modelCb.Items.Add("(모델 없음)");
                _modelCb.SelectedIndex = 0;
            }
        });
    }

    private async Task RunIndexAsync()
    {
        var folder = _folderBox.Text.Trim();
        if (string.IsNullOrEmpty(folder))
        {
            MessageBox.Show("폴더를 먼저 선택하세요.", "경고",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        ApplyConfig();
        _indexBtn.Enabled = false;
        _indexBtn.Text    = "인덱싱 중…";
        _logBox.Clear();

        void Log(string msg) => Invoke(() =>
        {
            _logBox.AppendText(msg + "\n");
            _logBox.ScrollToCaret();
        });

        try
        {
            Log($"폴더 스캔 중: {folder}");
            var (added, skipped, errors) = await _rag.IndexFolderAsync(
                folder,
                _config.Provider == "Ollama" ? _config.GetEffectiveUrl() : "",
                Log);
            Log($"\n✅ 완료 — {added}청크 추가, {skipped}파일 생략, {errors}오류");
        }
        finally
        {
            _indexBtn.Enabled = true;
            _indexBtn.Text    = "▶  인덱싱 시작";
        }
    }

    private void OnClearDb(object? sender, EventArgs e)
    {
        if (MessageBox.Show("인덱싱 데이터를 모두 삭제하시겠습니까?", "확인",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
        {
            new VectorStoreService().Clear();
            _logBox.AppendText("DB가 초기화되었습니다.\n");
        }
    }

    private void ApplyConfig()
    {
        _config.Folder   = _folderBox.Text.Trim();
        _config.Provider = _providerCb.SelectedItem?.ToString() ?? "Ollama";
        _config.BaseUrl  = _urlBox.Text.Trim();
        _config.Model    = _modelCb.SelectedItem?.ToString() ?? "";
        _config.Save();
    }
}
