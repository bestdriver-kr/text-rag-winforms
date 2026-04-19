using OllamaRAG.Services;

namespace OllamaRAG.Forms;

/// <summary>
/// 모델 빠른 선택 팝업 - 상태바의 모델 레이블 클릭 시 표시
/// </summary>
public class ModelPickerForm : Form
{
    public string? SelectedModel { get; private set; }

    private readonly ListBox _list;

    public ModelPickerForm(string provider, string url, string currentModel)
    {
        Text            = "모델 선택";
        Size            = new Size(280, 340);
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition   = FormStartPosition.Manual;
        BackColor       = Theme.Main;
        ForeColor       = Theme.Text;
        TopMost         = true;

        var titleLbl = new Label
        {
            Text      = "모델 선택",
            ForeColor = Theme.Accent,
            Font      = new Font("맑은 고딕", 10f, FontStyle.Bold),
            Dock      = DockStyle.Top,
            Height    = 36,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Theme.Main,
        };

        _list = new ListBox
        {
            Dock            = DockStyle.Fill,
            BackColor       = Theme.SidebarBtn,
            ForeColor       = Theme.Text,
            BorderStyle     = BorderStyle.None,
            Font            = Theme.FontNormal,
            SelectionMode   = SelectionMode.One,
        };
        _list.DoubleClick += (_, _) => SelectAndClose();

        var loadingLbl = new Label
        {
            Text      = "모델 목록 조회 중…",
            ForeColor = Theme.Text2,
            Font      = Theme.FontSmall,
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Theme.Main,
        };

        var sep = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Theme.Border };

        var selectBtn = new Button
        {
            Text   = "선택",
            Dock   = DockStyle.Bottom,
            Height = 36,
        };
        Theme.ApplyButton(selectBtn);
        selectBtn.Click += (_, _) => SelectAndClose();

        var contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Main };
        contentPanel.Controls.Add(loadingLbl);

        Controls.Add(contentPanel);
        Controls.Add(sep);
        Controls.Add(selectBtn);
        Controls.Add(titleLbl);

        // 비동기로 모델 목록 조회
        _ = LoadModelsAsync(provider, url, currentModel, loadingLbl, contentPanel);
    }

    private async Task LoadModelsAsync(
        string provider, string url, string currentModel,
        Label loadingLbl, Panel contentPanel)
    {
        List<string> models;
        if (provider == "Ollama")
            models = await new OllamaService(url).GetModelsAsync();
        else
            models = await new OpenAICompatibleService(url).GetModelsAsync();

        if (IsDisposed) return;
        Invoke(() =>
        {
            loadingLbl.Visible = false;
            contentPanel.Controls.Remove(loadingLbl);

            if (models.Count == 0)
            {
                contentPanel.Controls.Add(new Label
                {
                    Text      = "설치된 모델이 없습니다",
                    ForeColor = Theme.Text2,
                    Font      = Theme.FontSmall,
                    Dock      = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Theme.Main,
                });
                return;
            }

            _list.Items.AddRange([.. models]);
            contentPanel.Controls.Add(_list);

            // 현재 모델 선택 표시
            int idx = models.IndexOf(currentModel);
            if (idx >= 0) _list.SelectedIndex = idx;
        });
    }

    private void SelectAndClose()
    {
        if (_list.SelectedItem is string m)
        {
            SelectedModel = m;
            DialogResult  = DialogResult.OK;
        }
    }
}
