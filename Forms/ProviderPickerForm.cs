using OllamaRAG.Models;

namespace OllamaRAG.Forms;

/// <summary>
/// AI 제공자 빠른 선택 팝업 - 상태바의 프로바이더 레이블 클릭 시 표시
/// </summary>
public class ProviderPickerForm : Form
{
    public AppConfig UpdatedConfig { get; }

    private readonly Dictionary<string, RadioButton> _radios = [];
    private readonly TextBox _urlBox;

    public ProviderPickerForm(AppConfig config)
    {
        UpdatedConfig   = config;
        Text            = "AI 제공자 선택";
        Size            = new Size(320, 380);
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition   = FormStartPosition.Manual;
        BackColor       = Theme.Main;
        ForeColor       = Theme.Text;
        TopMost         = true;

        var titleLbl = new Label
        {
            Text      = "AI 제공자 선택",
            ForeColor = Theme.Accent,
            Font      = new Font("맑은 고딕", 10f, FontStyle.Bold),
            Dock      = DockStyle.Top,
            Height    = 36,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Theme.Main,
        };

        var body = new Panel
        {
            Dock      = DockStyle.Fill,
            Padding   = new Padding(14, 8, 14, 8),
            BackColor = Theme.Main,
        };

        // 제공자 라디오 버튼
        var radioPanel = new FlowLayoutPanel
        {
            Dock          = DockStyle.Top,
            Height        = 140,
            FlowDirection = FlowDirection.TopDown,
            WrapContents  = false,
            BackColor     = Theme.Main,
        };

        foreach (var name in AppConfig.Providers.Keys)
        {
            var rb = new RadioButton
            {
                Text      = name,
                ForeColor = Theme.Text,
                Font      = Theme.FontNormal,
                BackColor = Theme.Main,
                Checked   = name == config.Provider,
                AutoSize  = true,
                Padding   = new Padding(4, 4, 0, 0),
            };
            _radios[name] = rb;
            radioPanel.Controls.Add(rb);
        }

        // URL 입력 필드
        var urlLabel = new Label
        {
            Text      = "접속 URL (직접 입력 시 필수)",
            ForeColor = Theme.Text2,
            Font      = Theme.FontSmall,
            Dock      = DockStyle.Top,
            Height    = 20,
            BackColor = Theme.Main,
        };

        _urlBox = new TextBox
        {
            Text       = config.BaseUrl,
            BackColor  = Theme.SidebarBtn,
            ForeColor  = Theme.Text,
            Font       = Theme.FontSmall,
            BorderStyle= BorderStyle.FixedSingle,
            Dock       = DockStyle.Top,
            Height     = 26,
        };

        body.Controls.Add(_urlBox);
        body.Controls.Add(urlLabel);
        body.Controls.Add(radioPanel);

        var sep = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Theme.Border };

        var selectBtn = new Button
        {
            Text   = "선택",
            Dock   = DockStyle.Bottom,
            Height = 36,
        };
        Theme.ApplyButton(selectBtn);
        selectBtn.Click += OnSelect;

        Controls.Add(body);
        Controls.Add(sep);
        Controls.Add(selectBtn);
        Controls.Add(titleLbl);
    }

    private void OnSelect(object? sender, EventArgs e)
    {
        var chosen = _radios.FirstOrDefault(kv => kv.Value.Checked).Key ?? "Ollama";
        var url    = _urlBox.Text.Trim();

        UpdatedConfig.Provider = chosen;
        UpdatedConfig.BaseUrl  = chosen != "직접 입력"
            ? AppConfig.Providers.GetValueOrDefault(chosen, "")
            : url;
        UpdatedConfig.Model = "";   // 모델은 자동 재선택

        DialogResult = DialogResult.OK;
    }
}
