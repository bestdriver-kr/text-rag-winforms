namespace OllamaRAG;

/// <summary>
/// 앱 전체에서 사용하는 색상 및 폰트 상수
/// </summary>
static class Theme
{
    // 배경색
    public static readonly Color Main      = Color.FromArgb(24,  24,  37);   // #181825 메인 배경
    public static readonly Color Sidebar   = Color.FromArgb(30,  30,  46);   // #1e1e2e 사이드바
    public static readonly Color Chat      = Color.FromArgb(30,  30,  46);   // #1e1e2e 채팅 영역
    public static readonly Color InputBg   = Color.FromArgb(49,  50,  68);   // #313244 입력창
    public static readonly Color SidebarBtn= Color.FromArgb(42,  42,  62);   // #2a2a3e 사이드바 버튼
    public static readonly Color SidebarSel= Color.FromArgb(49,  50,  68);   // #313244 선택된 대화
    public static readonly Color Border    = Color.FromArgb(69,  71,  90);   // #45475a 구분선

    // 텍스트색
    public static readonly Color Text      = Color.FromArgb(205, 214, 244);  // #cdd6f4 기본 텍스트
    public static readonly Color Text2     = Color.FromArgb(166, 173, 200);  // #a6adc8 보조 텍스트
    public static readonly Color Accent    = Color.FromArgb(137, 180, 250);  // #89b4fa 강조(파랑)
    public static readonly Color Ok        = Color.FromArgb(166, 227, 161);  // #a6e3a1 성공(초록)
    public static readonly Color Err       = Color.FromArgb(243, 139, 168);  // #f38ba8 오류(빨강)
    public static readonly Color Warn      = Color.FromArgb(249, 226, 175);  // #f9e2af 경고(노랑)
    public static readonly Color Btn       = Color.FromArgb(29,  78,  216);  // #1d4ed8 버튼

    // 폰트
    public static readonly Font FontNormal  = new("맑은 고딕", 10f);
    public static readonly Font FontSmall   = new("맑은 고딕",  9f);
    public static readonly Font FontBold    = new("맑은 고딕", 10f, FontStyle.Bold);
    public static readonly Font FontSmallB  = new("맑은 고딕",  9f, FontStyle.Bold);
    public static readonly Font FontTitle   = new("맑은 고딕", 11f, FontStyle.Bold);
    public static readonly Font FontInput   = new("맑은 고딕", 12f);

    /// <summary>버튼에 다크 테마 기본 스타일 적용</summary>
    public static void ApplyButton(Button btn, Color? bg = null, Color? fg = null)
    {
        btn.BackColor = bg ?? Btn;
        btn.ForeColor = fg ?? Color.White;
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.Font = FontBold;
        btn.Cursor = Cursors.Hand;
    }
}
