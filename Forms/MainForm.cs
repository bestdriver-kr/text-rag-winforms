using OllamaRAG.Models;
using OllamaRAG.Services;

namespace OllamaRAG.Forms;

public class MainForm : Form
{
    // ── 데이터 ──────────────────────────────────────────────────────────────
    private AppConfig _config = AppConfig.Load();
    private List<Conversation> _conversations = Conversation.LoadAll();
    private string? _currentId;
    private bool _busy;
    private readonly RagService _rag = new();

    // ── UI 컨트롤 ────────────────────────────────────────────────────────────
    private Panel        _sidebar      = null!;
    private Panel        _convListPanel = null!;
    private RichTextBox  _chat         = null!;
    private RichTextBox  _input        = null!;
    private Button       _sendBtn      = null!;
    private Label        _titleLbl     = null!;
    private Label        _folderLbl    = null!;
    private Label        _modelLbl     = null!;
    private Label        _providerLbl  = null!;

    public MainForm()
    {
        Text            = "Ollama RAG";
        Size            = new Size(1150, 800);
        MinimumSize     = new Size(820, 600);
        BackColor       = Theme.Main;
        ForeColor       = Theme.Text;
        Font            = Theme.FontNormal;
        StartPosition   = FormStartPosition.CenterScreen;

        BuildUI();
        RefreshSidebar();
        RefreshStatus();
    }

    // ══════════════════════════════════════════════════════════════════════════
    // UI 구성
    // ══════════════════════════════════════════════════════════════════════════
    private void BuildUI()
    {
        // 좌/우 분할 패널
        // MinSize와 SplitterDistance는 폼이 실제 크기를 가진 후(Load)에 설정해야 함
        var split = new SplitContainer
        {
            Dock            = DockStyle.Fill,
            FixedPanel      = FixedPanel.Panel1,
            BackColor       = Theme.Border,
            IsSplitterFixed = true,
        };
        Controls.Add(split);
        Load += (_, _) =>
        {
            split.Panel1MinSize   = 180;
            split.Panel2MinSize   = 300;
            split.SplitterDistance = 230;
        };

        BuildSidebar(split.Panel1);
        BuildMainArea(split.Panel2);
    }

    // ── 좌측 사이드바 ────────────────────────────────────────────────────────
    private void BuildSidebar(SplitterPanel panel)
    {
        _sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Sidebar };
        panel.Controls.Add(_sidebar);

        // 앱 이름
        var appName = new Label
        {
            Text      = "Ollama RAG",
            ForeColor = Theme.Accent,
            Font      = new Font("맑은 고딕", 13f, FontStyle.Bold),
            Dock      = DockStyle.Top,
            Height    = 48,
            Padding   = new Padding(14, 12, 0, 0),
            BackColor = Theme.Sidebar,
        };
        _sidebar.Controls.Add(appName);

        // 새 대화 버튼
        var newBtn = new Button
        {
            Text   = "＋  새 대화",
            Dock   = DockStyle.Top,
            Height = 38,
            Margin = new Padding(10, 4, 10, 4),
        };
        Theme.ApplyButton(newBtn);
        newBtn.Click += (_, _) => NewConversation();
        _sidebar.Controls.Add(newBtn);

        // 구분선
        _sidebar.Controls.Add(MakeSeparator(DockStyle.Top));

        // 대화 목록 (스크롤 가능한 패널)
        _convListPanel = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = Theme.Sidebar,
            AutoScroll = true,
        };
        _sidebar.Controls.Add(_convListPanel);

        // 구분선 + 설정 버튼 (하단)
        _sidebar.Controls.Add(MakeSeparator(DockStyle.Bottom));

        var settingsBtn = new Button
        {
            Text      = "⚙   설정",
            Dock      = DockStyle.Bottom,
            Height    = 38,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding   = new Padding(14, 0, 0, 0),
        };
        Theme.ApplyButton(settingsBtn, Theme.Sidebar, Theme.Text2);
        settingsBtn.Click += (_, _) => new SettingsForm(_config, _rag).ShowDialog(this);
        _sidebar.Controls.Add(settingsBtn);

        // Controls.Add 순서가 역순이므로 재정렬
        _sidebar.Controls.SetChildIndex(appName, 0);
        _sidebar.Controls.SetChildIndex(newBtn, 1);
    }

    // ── 우측 메인 영역 ────────────────────────────────────────────────────────
    private void BuildMainArea(SplitterPanel panel)
    {
        var main = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Main };
        panel.Controls.Add(main);

        // ① 상단 타이틀 바
        var titleBar = new Panel
        {
            Dock      = DockStyle.Top,
            Height    = 52,
            BackColor = Theme.Main,
            Padding   = new Padding(18, 0, 18, 0),
        };
        main.Controls.Add(titleBar);

        _titleLbl = new Label
        {
            Text      = "대화를 선택하거나 새 대화를 시작하세요",
            ForeColor = Theme.Text,
            Font      = Theme.FontTitle,
            AutoSize  = false,
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
        };
        titleBar.Controls.Add(_titleLbl);

        // 상태 레이블 (오른쪽: 폴더 | 모델 | 프로바이더)
        var statusPanel = new FlowLayoutPanel
        {
            Dock          = DockStyle.Right,
            Width         = 500,
            BackColor     = Theme.Main,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents  = false,
            AutoSize      = false,
        };
        titleBar.Controls.Add(statusPanel);

        _providerLbl = MakeStatusLabel("", Theme.Text2, () => ShowProviderPicker());
        _modelLbl    = MakeStatusLabel("", Theme.Accent, () => ShowModelPicker());
        _folderLbl   = MakeStatusLabel("", Theme.Text2, () => PickFolder());

        statusPanel.Controls.AddRange([_providerLbl, _modelLbl, _folderLbl]);

        // ② 구분선
        main.Controls.Add(MakeSeparator(DockStyle.Top));

        // ③ 입력 영역 (하단 고정)
        var inputPanel = new Panel
        {
            Dock      = DockStyle.Bottom,
            Height    = 160,
            BackColor = Theme.Main,
            Padding   = new Padding(16, 10, 16, 10),
        };
        main.Controls.Add(inputPanel);

        var inputBox = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = Theme.InputBg,
            Padding   = new Padding(0),
        };
        inputPanel.Controls.Add(inputBox);

        _input = new RichTextBox
        {
            Dock        = DockStyle.Fill,
            BackColor   = Theme.InputBg,
            ForeColor   = Theme.Text,
            Font        = Theme.FontInput,
            BorderStyle = BorderStyle.None,
            ScrollBars  = RichTextBoxScrollBars.Vertical,
            Padding     = new Padding(12, 10, 12, 10),
        };
        _input.KeyDown += OnInputKeyDown;
        inputBox.Controls.Add(_input);

        _sendBtn = new Button
        {
            Text   = "전송\n▶",
            Dock   = DockStyle.Right,
            Width  = 72,
        };
        Theme.ApplyButton(_sendBtn);
        _sendBtn.Click += (_, _) => _ = SendMessageAsync();
        inputBox.Controls.Add(_sendBtn);

        var hint = new Label
        {
            Text      = "Enter: 전송  │  Shift+Enter: 줄바꿈",
            Dock      = DockStyle.Bottom,
            Height    = 18,
            ForeColor = Theme.Text2,
            Font      = Theme.FontSmall,
            TextAlign = ContentAlignment.MiddleRight,
            BackColor = Theme.Main,
        };
        inputPanel.Controls.Add(hint);

        // ④ 구분선 (입력 위)
        main.Controls.Add(MakeSeparator(DockStyle.Bottom));

        // ⑤ 채팅 표시 영역
        _chat = new RichTextBox
        {
            Dock        = DockStyle.Fill,
            BackColor   = Theme.Chat,
            ForeColor   = Theme.Text,
            Font        = Theme.FontNormal,
            ReadOnly    = true,
            BorderStyle = BorderStyle.None,
            ScrollBars  = RichTextBoxScrollBars.Vertical,
            Padding     = new Padding(24, 20, 24, 20),
        };
        main.Controls.Add(_chat);

        ShowWelcome();
    }

    // ══════════════════════════════════════════════════════════════════════════
    // 상태 바
    // ══════════════════════════════════════════════════════════════════════════
    private void RefreshStatus()
    {
        var folder   = _config.Folder;
        var model    = _config.Model;
        var provider = _config.Provider;

        _folderLbl.Text   = string.IsNullOrEmpty(folder)
            ? "⚙ 설정 필요   "
            : $"📁 {Path.GetFileName(folder)}   ";
        _modelLbl.Text    = $"🤖 {model}   ";
        _providerLbl.Text = $"🔌 {provider}";
    }

    private void PickFolder()
    {
        using var dlg = new FolderBrowserDialog { Description = "문서 폴더 선택" };
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _config.Folder = dlg.SelectedPath;
            _config.Save();
            RefreshStatus();
        }
    }

    private void ShowModelPicker()
    {
        var provider = _config.Provider;
        var url      = _config.GetEffectiveUrl();
        var current  = _config.Model;

        // 팝업 위치 계산
        var pos = _modelLbl.PointToScreen(new Point(0, _modelLbl.Height + 4));
        using var popup = new ModelPickerForm(provider, url, current);
        popup.Location = pos;
        if (popup.ShowDialog(this) == DialogResult.OK && popup.SelectedModel is { } m)
        {
            _config.Model = m;
            _config.Save();
            RefreshStatus();
        }
    }

    private void ShowProviderPicker()
    {
        var pos = _providerLbl.PointToScreen(new Point(0, _providerLbl.Height + 4));
        using var popup = new ProviderPickerForm(_config);
        popup.Location = pos;
        if (popup.ShowDialog(this) == DialogResult.OK)
        {
            _config = popup.UpdatedConfig;
            _config.Save();
            RefreshStatus();
            // 프로바이더 변경 후 첫 모델 자동 선택
            _ = AutoPickFirstModelAsync();
        }
    }

    private async Task AutoPickFirstModelAsync()
    {
        var provider = _config.Provider;
        var url      = _config.GetEffectiveUrl();
        List<string> models;

        if (provider == "Ollama")
            models = await new OllamaService(url).GetModelsAsync();
        else
            models = await new OpenAICompatibleService(url).GetModelsAsync();

        if (models.Count > 0)
        {
            _config.Model = models[0];
            _config.Save();
            Invoke(RefreshStatus);
        }
    }

    // ══════════════════════════════════════════════════════════════════════════
    // 대화 관리
    // ══════════════════════════════════════════════════════════════════════════
    private void RefreshSidebar()
    {
        _convListPanel.Controls.Clear();

        if (_conversations.Count == 0)
        {
            _convListPanel.Controls.Add(new Label
            {
                Text      = "대화가 없습니다",
                ForeColor = Theme.Text2,
                Font      = Theme.FontSmall,
                Dock      = DockStyle.Top,
                Height    = 32,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Theme.Sidebar,
            });
            return;
        }

        // 최신 순으로 정렬
        foreach (var conv in _conversations.OrderByDescending(c => c.CreatedAt))
            _convListPanel.Controls.Add(MakeConvRow(conv));
    }

    private Panel MakeConvRow(Conversation conv)
    {
        bool selected = conv.Id == _currentId;
        var bg = selected ? Theme.SidebarSel : Theme.Sidebar;

        var row = new Panel
        {
            Dock      = DockStyle.Top,
            Height    = 42,
            BackColor = bg,
            Cursor    = Cursors.Hand,
            Padding   = new Padding(10, 0, 4, 0),
        };

        var lbl = new Label
        {
            Text      = conv.Title,
            ForeColor = selected ? Theme.Text : Theme.Text2,
            Font      = Theme.FontNormal,
            AutoSize  = false,
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = bg,
            Cursor    = Cursors.Hand,
        };

        var delBtn = new Button
        {
            Text      = "×",
            Width     = 28,
            Dock      = DockStyle.Right,
            FlatStyle = FlatStyle.Flat,
            BackColor = bg,
            ForeColor = Theme.Text2,
            Font      = Theme.FontSmall,
            Cursor    = Cursors.Hand,
        };
        delBtn.FlatAppearance.BorderSize = 0;
        delBtn.Click += (_, _) => DeleteConversation(conv.Id);

        row.Controls.Add(lbl);
        row.Controls.Add(delBtn);

        // 클릭으로 대화 로드
        foreach (Control c in new Control[] { row, lbl })
            c.Click += (_, _) => LoadConversation(conv.Id);

        // 호버 효과
        foreach (Control c in new Control[] { row, lbl, delBtn })
        {
            c.MouseEnter += (_, _) => { row.BackColor = lbl.BackColor = delBtn.BackColor = Theme.SidebarBtn; };
            c.MouseLeave += (_, _) =>
            {
                var hoverBg = conv.Id == _currentId ? Theme.SidebarSel : Theme.Sidebar;
                row.BackColor = lbl.BackColor = delBtn.BackColor = hoverBg;
            };
        }

        return row;
    }

    private void NewConversation()
    {
        var conv = new Conversation();
        _conversations.Insert(0, conv);
        _currentId = conv.Id;
        Conversation.SaveAll(_conversations);
        RefreshSidebar();
        _titleLbl.Text = conv.Title;
        ShowWelcome();
    }

    private void LoadConversation(string id)
    {
        _currentId = id;
        var conv = _conversations.FirstOrDefault(c => c.Id == id);
        if (conv is null) return;

        _titleLbl.Text = conv.Title;
        RefreshSidebar();
        RenderConversation(conv);
    }

    private void DeleteConversation(string id)
    {
        _conversations.RemoveAll(c => c.Id == id);
        Conversation.SaveAll(_conversations);
        if (_currentId == id)
        {
            _currentId = null;
            _titleLbl.Text = "대화를 선택하거나 새 대화를 시작하세요";
            ShowWelcome();
        }
        RefreshSidebar();
    }

    private void RenderConversation(Conversation conv)
    {
        _chat.Clear();
        foreach (var msg in conv.Messages)
            InsertMessage(msg.Role, msg.Content, msg.Sources);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // 채팅 표시
    // ══════════════════════════════════════════════════════════════════════════
    private void ShowWelcome()
    {
        _chat.Clear();
        AppendChat("\n\nOllama RAG에 오신 것을 환영합니다!\n", Theme.Text2, italic: true, center: true);
        AppendChat("문서를 인덱싱한 후 질문을 입력하세요.\n", Theme.Text2, italic: true, center: true);
        AppendChat("\n무엇이든 물어보세요.\n", Theme.Text2, italic: true, center: true);
    }

    private void InsertMessage(string role, string content, List<string> sources)
    {
        if (role == "user")
        {
            AppendChat("나  \n", Theme.Accent, bold: true);
            AppendChat(content + "\n", Theme.Text);
        }
        else
        {
            AppendChat("AI  \n", Theme.Ok, bold: true);

            bool isErr = content.StartsWith("오류") || content.StartsWith("LLM 오류") ||
                         content.StartsWith("임베딩") || content.StartsWith("인덱싱") ||
                         content.StartsWith("문서가");
            AppendChat(content + "\n", isErr ? Theme.Err : Theme.Text);

            if (sources.Count > 0)
                AppendChat($"📎 {string.Join(", ", sources)}\n", Theme.Text2, small: true);
        }
        AppendChat("\n", Theme.Text);
        _chat.ScrollToCaret();
    }

    /// <summary>RichTextBox에 색상/스타일 지정 텍스트 추가</summary>
    private void AppendChat(string text, Color color,
        bool bold = false, bool italic = false, bool small = false, bool center = false)
    {
        _chat.SelectionStart  = _chat.TextLength;
        _chat.SelectionLength = 0;
        _chat.SelectionColor  = color;
        _chat.SelectionAlignment = center ? HorizontalAlignment.Center : HorizontalAlignment.Left;

        var style = (bold ? FontStyle.Bold : FontStyle.Regular) |
                    (italic ? FontStyle.Italic : FontStyle.Regular);
        float size = small ? 9f : 10f;
        _chat.SelectionFont = new Font("맑은 고딕", size, style);
        _chat.AppendText(text);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // 메시지 전송
    // ══════════════════════════════════════════════════════════════════════════
    private void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Return && !e.Shift)
        {
            e.SuppressKeyPress = true;
            _ = SendMessageAsync();
        }
    }

    private async Task SendMessageAsync()
    {
        if (_busy) return;

        var question = _input.Text.Trim();
        if (string.IsNullOrEmpty(question)) return;

        // 대화 없으면 자동 생성
        if (_currentId is null) NewConversation();
        var conv = _conversations.FirstOrDefault(c => c.Id == _currentId);
        if (conv is null) return;

        // 첫 메시지로 제목 설정
        if (conv.Messages.Count == 0)
        {
            conv.Title = question.Length > 20 ? question[..20] + "…" : question;
            _titleLbl.Text = conv.Title;
        }

        _input.Clear();
        _busy = true;
        _sendBtn.Enabled = false;

        // 사용자 메시지 표시
        var userMsg = new ChatMessage { Role = "user", Content = question };
        conv.Messages.Add(userMsg);
        InsertMessage("user", question, []);

        // 로딩 표시
        AppendChat("AI 응답 중…\n", Theme.Text2, italic: true);
        _chat.ScrollToCaret();

        try
        {
            var (answer, sources) = await _rag.QueryAsync(
                question,
                _config.Model,
                _config.Provider,
                _config.GetEffectiveUrl());

            // 로딩 텍스트 제거
            _chat.ReadOnly = false;
            int removeLen = "AI 응답 중…\n".Length + 1; // +1 for newline
            _chat.Select(_chat.TextLength - removeLen, removeLen);
            _chat.SelectedText = "";
            _chat.ReadOnly = true;

            var aiMsg = new ChatMessage { Role = "assistant", Content = answer, Sources = sources };
            conv.Messages.Add(aiMsg);
            InsertMessage("assistant", answer, sources);
            Conversation.SaveAll(_conversations);
            RefreshSidebar();
        }
        finally
        {
            _busy = false;
            _sendBtn.Enabled = true;
        }
    }

    // ══════════════════════════════════════════════════════════════════════════
    // 헬퍼
    // ══════════════════════════════════════════════════════════════════════════
    private static Label MakeStatusLabel(string text, Color color, Action onClick)
    {
        var lbl = new Label
        {
            Text      = text,
            ForeColor = color,
            Font      = Theme.FontSmall,
            AutoSize  = true,
            Cursor    = Cursors.Hand,
            BackColor = Theme.Main,
            Padding   = new Padding(4, 0, 4, 0),
            TextAlign = ContentAlignment.MiddleCenter,
        };
        lbl.Click     += (_, _) => onClick();
        lbl.MouseEnter += (_, _) => lbl.ForeColor = Theme.Accent;
        lbl.MouseLeave += (_, _) => lbl.ForeColor = color;
        return lbl;
    }

    private static Panel MakeSeparator(DockStyle dock) => new()
    {
        Dock      = dock,
        Height    = 1,
        Width     = 1,
        BackColor = Theme.Border,
    };
}
