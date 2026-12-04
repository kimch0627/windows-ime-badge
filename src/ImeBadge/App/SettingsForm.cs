using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ImeBadge;

/// <summary>설정 창의 페이지. 순서가 왼쪽 탐색 목록의 순서다.</summary>
enum SettingsPage { Appearance, Display, General, Excluded, Missed, Experimental, About }

/// <summary>설정 창의 실험 기능 페이지가 트레이 프로그램(<see cref="BadgeForm"/>)에 부탁하는 일.</summary>
interface IExperimentHost
{
    /// <summary>화면의 이 사각형(설정 창의 [보기] 단추) 둘레에서 커서 소나를 한 번 보여 준다.</summary>
    void PreviewSonar(Rectangle screen);

    /// <summary>화면의 이 사각형(설정 창의 [보기] 단추) 아래에 실험 기능의 경고 말풍선을 한 번 보여 준다(VW-06).</summary>
    void PreviewCallout(CalloutPreview which, Rectangle screen);
}

/// <summary>설정 창에서 미리 볼 수 있는 말풍선.</summary>
enum CalloutPreview { Password, FocusSteal }

/// <summary>
/// 설정 창. Windows 11 설정 앱처럼 왼쪽 탐색 목록에서 페이지를 고르고, 페이지마다 아이콘·제목·설명이 붙은 카드로 항목을 보여 준다.
/// 바꾸는 즉시 실제 배지에 반영되어(WYSIWYG) 창 밖 배지로 결과를 바로 볼 수 있고,
/// 저장도 바로 한다(Windows 11 설정 앱과 같다. 슬라이더를 끄는 동안처럼 몰린 변경은 <see cref="SaveDelayMs"/> 뒤 한 번).
/// 닫기·X·Esc 는 그대로 닫고, [되돌리기]를 누르면 창을 열었을 때의 설정으로 돌아간다. 1.15 까지는 X 로 닫으면 조용히 되돌아갔다(UX-02).
/// 편집은 복사본(<see cref="_draft"/>)에 하고 매번 실제 설정(<see cref="_live"/>)으로 복사한다.
/// 미리보기는 실제 렌더러(<see cref="BadgeRenderer"/>)로 그려 창 밖 배지와 똑같이 보인다.
/// 뼈대 컨트롤(탐색 목록·카드·페이지)은 SettingsControls.cs 에 있다.
/// </summary>
sealed class SettingsForm : Form
{
    readonly Settings _live;
    readonly Settings _draft;
    readonly Settings _original;   // [되돌리기]가 돌아갈 값(창을 열었을 때)
    readonly AppPaths _paths;
    readonly Action _checkUpdates;
    readonly IExperimentHost _experiments;
    readonly MissedAppTracker _missed;   // "배지가 안 뜬 앱" 목록. 트레이 프로그램이 모으고 이 창은 보여 주기만 한다
    readonly bool _builtKorean = Strings.IsKorean;   // 이 창을 만들 때의 언어. 바뀌면 새 창으로 갈아 끼운다
    bool _autostart, _originalAutostart, _dirty, _loading, _detached;
    string? _originalAutostartCommand;   // 창을 열 때 Run 키에 적혀 있던 명령. [되돌리기]가 경로까지 그대로 되살린다
    AccentButton _revert = null!;
    /// <summary>값이 바뀐 뒤 저장할 때까지 기다리는 시간. 슬라이더를 끄는 동안 파일을 수십 번 쓰지 않게 마지막 변경 뒤 한 번 저장한다.</summary>
    const int SaveDelayMs = 400;
    readonly System.Windows.Forms.Timer _saveTimer = new() { Interval = SaveDelayMs };

    TilePicker _theme = null!, _style = null!, _character = null!, _placement = null!;
    AccentSlider _size = null!, _opacity = null!, _badgeWidth = null!, _badgeHeight = null!;
    ThemedComboBox _language = null!, _poll = null!, _calloutSize = null!;
    SettingsCard _suggestCard = null!;
    readonly WrapRow _suggestRow = new();
    readonly List<AccentButton> _suggestChips = new();
    TilePicker _visibility = null!;
    SettingsCard _keysCard = null!;
    InputTextBox _excludeInput = null!;
    InputFrame _excludeFrame = null!;
    ContextMenuStrip? _appsMenu;
    ColorSwatches _hangulColor = null!, _englishColor = null!;
    Label _hangulHex = null!, _englishHex = null!;
    ToggleSwitch _autostartBox = null!, _fullscreen = null!, _hotkey = null!, _updates = null!, _trayStateBox = null!, _animate = null!, _capsLock = null!, _shiftHold = null!,
        _shiftNow = null!, _insert = null!, _sonar = null!, _sonarSwitch = null!, _focusSteal = null!, _selection = null!,
        _password = null!, _keepMode = null!, _herdrCaret = null!;
    HotkeyBox _hotkeyBox = null!, _sonarHotkeyBox = null!;
    PreviewPanel _preview = null!;
    SettingsCard _previewCard = null!;
    AccentButton _previewToggle = null!;
    PinnedCardHost _previewHost = null!;
    /// <summary>미리보기를 접었는가. 앱이 도는 동안 기억해 설정 창을 다시 열어도(언어를 바꿔 새로 열 때 포함) 그대로다.</summary>
    static bool _previewCollapsed;
    SettingsCard _updateCard = null!, _diagCard = null!;
    SettingsCard _startCard = null!;   // 모양 페이지 맨 위의 "시작하기" 안내(Settings.ShowOnboarding)
    SectionHeader _excludeHeader = null!;
    CardStack _excludePage = null!;
    readonly List<Control> _excludeRows = new();
    // "배지가 안 뜬 앱" 페이지: 앱마다 카드 한 장. 목록이 바뀌었을 때(Version)만 다시 만든다.
    ToggleSwitch _trackMissed = null!;
    SettingsCard _missedCard = null!;
    AccentButton _missedCopy = null!, _missedClear = null!;
    SectionHeader _missedHeader = null!;
    CardStack _missedPage = null!;
    readonly List<Control> _missedRows = new();
    int _missedVersion = -1;
    /// <summary>"배지가 안 뜬 앱" 페이지를 보고 있는 동안 목록이 바뀌었는지 1초마다 본다(다른 앱에서 입력하는 사이 늘어난다).</summary>
    readonly System.Windows.Forms.Timer _missedTimer = new() { Interval = 1000 };

    NavList _nav = null!;
    PageHeader _header = null!;
    CommandBar _commands = null!;
    Panel _content = null!;
    readonly CardStack[] _pages = new CardStack[Pages.Length];

    readonly ToolTip _tips = new() { AutoPopDelay = 12000 };
    readonly Font _sectionFont, _hintFont;
    // "점, 바뀔 때 1.5초 글자" 미리보기용. 실제 배지처럼 설정이 바뀐 직후 1.5초는 글자 배지를, 그 뒤엔 점을 보여 준다.
    readonly System.Windows.Forms.Timer _flashTimer = new() { Interval = BadgeForm.FlashMs };
    bool _flashing;
    // "진단 정보 복사" 를 누른 뒤 잠깐 "복사했습니다" 를 보여 준다.
    readonly System.Windows.Forms.Timer _copiedTimer = new() { Interval = 2500 };

    // 언어를 바꿔 새 창으로 갈아 끼울 때 이어받는 창 상태(Reopen).
    Rectangle? _restoreBounds;
    bool _restoreMaximized, _focusLanguage;
    int _restoreScroll;

    /// <summary>페이지마다 탐색 목록의 아이콘과 문구 키(nav.{key}, page.{key}.desc). 순서는 <see cref="SettingsPage"/> 와 같다.</summary>
    static readonly (string glyph, string key)[] Pages =
    {
        (Glyphs.Appearance, "appearance"), (Glyphs.Display, "display"), (Glyphs.General, "general"), (Glyphs.Apps, "excluded"),
        (Glyphs.Search, "missed"), (Glyphs.Experimental, "experimental"), (Glyphs.Info, "about"),
    };

    // 창 크기(96 DPI 기준 논리 픽셀). 처음에는 DefaultClient 로 열되 작업 영역보다 크면 줄이고, MinClient 보다 작게는 줄일 수 없다.
    // 최소 폭은 타일 다섯 개(테마·모양)가 카드 안에 잘리지 않고 들어가는 폭이다.
    static readonly Size DefaultClient = new(1040, 760), MinClient = new(800, 540);
    /// <summary>처음 열 때 작업 영역에서 차지할 수 있는 최대 비율(1366×768 노트북처럼 작은 화면에서 거의 전체 화면이 되지 않게).</summary>
    const float MaxAreaShare = 0.85f;
    const int NavWidth = 264, CommandHeight = 64;

    /// <summary>편집 중 값이 바뀔 때마다 발생. 실제 설정에는 이미 복사되어 있으니 다시 그리기만 하면 된다(저장은 <see cref="Applied"/>).</summary>
    public event Action? Changed;
    /// <summary>저장할 때 발생: 마지막 변경 뒤 <see cref="SaveDelayMs"/>, 또는 창을 닫을 때 저장하지 않은 변경이 남아 있으면.</summary>
    public event Action? Applied;
    /// <summary>UI 언어가 이 창을 만들 때와 달라졌다. 받는 쪽(BadgeForm)이 <see cref="Reopen"/> 으로 새 창을 만들고 이 창을 <see cref="Detach"/> 한다.</summary>
    public event Action? LanguageChanged;

    /// <param name="checkUpdates">"정보" 페이지의 [새 버전 확인]. 트레이 메뉴의 업데이트 확인과 같다.</param>
    /// <param name="experiments">실험 기능 페이지의 [보기] 등을 처리하는 쪽(트레이 프로그램).</param>
    /// <param name="missed">"배지가 안 뜬 앱" 목록(트레이 프로그램이 모은다).</param>
    public SettingsForm(Settings live, AppPaths paths, Action checkUpdates, IExperimentHost experiments, MissedAppTracker missed,
                        SettingsPage page = SettingsPage.Appearance)
        : this(live, live.Clone(), dirty: false, paths, checkUpdates, experiments, missed, page) { }

    /// <param name="original">[되돌리기]가 돌아갈 값. 새 창이 이전 창의 기준을 이어받을 때 넘긴다.</param>
    /// <param name="dirty">이미 편집이 있었는가(이어받은 창은 true).</param>
    SettingsForm(Settings live, Settings original, bool dirty, AppPaths paths, Action checkUpdates, IExperimentHost experiments, MissedAppTracker missed,
                 SettingsPage page)
    {
        _live = live;
        _draft = live.Clone();
        _original = original;
        _paths = paths;
        _checkUpdates = checkUpdates;
        _experiments = experiments;
        _missed = missed;
        _autostart = Autostart.IsEnabled();
        _originalAutostart = _autostart;
        _originalAutostartCommand = Autostart.ReadCommand();

        Text = Strings.Format("settings.title", AppInfo.ProductName);
        Icon = Icons.App;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true; MinimizeBox = true; ShowInTaskbar = true;
        StartPosition = FormStartPosition.Manual;   // 위치와 크기는 OnLoad 의 Place 가 정한다
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);   // 아래 픽셀 크기들은 96 DPI 기준. 고DPI 에서 WinForms 가 배율을 곱한다
        // 본문은 시스템 대화상자 글꼴보다 조금 크게(10pt): Windows 11 설정 앱의 본문 크기에 가깝다.
        using (var dialog = Theme.DialogFont) Font = new Font(dialog.FontFamily, Math.Max(10f, dialog.SizeInPoints));
        _sectionFont = Theme.SectionFont(Font);
        _hintFont = Theme.HintFont(Font);
        ClientSize = DefaultClient;

        _flashTimer.Tick += (_, _) => { _flashTimer.Stop(); _flashing = false; _preview.Invalidate(); };
        _copiedTimer.Tick += (_, _) =>
        {
            _copiedTimer.Stop();
            if (!_diagCard.IsDisposed) _diagCard.Description = Strings.Get("about.copyDiag.desc");
            if (!_missedCard.IsDisposed) _missedCard.Description = Strings.Get("missed.manage.desc");
        };
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); Applied?.Invoke(); };
        _missedTimer.Tick += (_, _) => { if (CurrentPage == SettingsPage.Missed) ReloadMissed(); };

        Build(page);
        LoadDraftIntoControls();
        _dirty = dirty;   // 컨트롤 초기화로 생긴 변경 알림은 실제 변경이 아니다
        if (!dirty) _saveTimer.Stop();   // 연 그대로면 저장할 것이 없다
        UpdateHint();
        _painted = Theme.Design = DesignThemes.Get(_draft.Theme);
        Theme.Apply(this);
        _missedTimer.Start();
    }

    /// <summary>이 창을 마지막으로 칠한 테마. 편집 중 테마가 바뀌면 창 전체를 새 색으로 다시 칠한다(<see cref="Recolor"/>).</summary>
    DesignTheme _painted;

    /// <summary>창과 모든 컨트롤을 현재 테마 색으로 다시 칠한다. 컨트롤을 새로 만들지 않으므로 편집 중인 값·포커스가 그대로다.</summary>
    void Recolor()
    {
        Theme.Apply(this);
        Theme.ApplyTitleBar(this);
        Invalidate(true);
    }

    /// <summary>같은 편집 상태(되돌리기 기준값·자동 시작)를 이어받는 새 창을 현재 언어로 만든다. 위치·크기·페이지·스크롤도 그대로.</summary>
    public SettingsForm Reopen()
    {
        var next = new SettingsForm(_live, _original, _dirty, _paths, _checkUpdates, _experiments, _missed, CurrentPage)
        {
            _autostart = _autostart, _originalAutostart = _originalAutostart, _originalAutostartCommand = _originalAutostartCommand,
        };
        next._autostartBox.Checked = _autostart;
        next.UpdateHint();
        if (IsHandleCreated)
        {
            next._restoreBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            next._restoreMaximized = WindowState == FormWindowState.Maximized;
            next._restoreScroll = -CurrentStack.AutoScrollPosition.Y;
            next._focusLanguage = ActiveControl == _language;
        }
        return next;
    }

    /// <summary>새 창에 편집을 넘겼다는 표시(언어를 바꿔 갈아 끼울 때). 닫을 때 남은 저장만 마친다.</summary>
    public void Detach() => _detached = true;

    /// <summary>
    /// 트레이 메뉴에서 바꾼 값(실제 설정)을 열려 있는 이 창에도 보여 준다. [되돌리기] 기준(창을 열었을 때)은 그대로라
    /// 트레이에서 바꾼 것도 되돌리기 대상이다. 이렇게 하지 않으면 창에서 다음 값을 바꿀 때 트레이에서 바꾼 값을 옛 값으로 덮어썼다.
    /// </summary>
    public void SyncFromLive()
    {
        if (IsDisposed || _detached) return;
        _draft.CopyFrom(_live);
        _autostart = Autostart.IsEnabled();
        LoadDraftIntoControls();
    }

    public SettingsPage CurrentPage => (SettingsPage)Math.Max(0, _nav.SelectedIndex);
    CardStack CurrentStack => _pages[(int)CurrentPage];

    /// <summary>다른 페이지로 옮긴다(트레이 메뉴의 "정보").</summary>
    public void ShowPage(SettingsPage page) => _nav.SelectedIndex = (int)page;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyTitleBar(this);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Place();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        PlacePreview();   // 창 크기가 정해지고 모든 컨트롤이 보이게 된 뒤에 다시 정한다
        if (_restoreScroll > 0) CurrentStack.AutoScrollPosition = new Point(0, _restoreScroll);
        if (_focusLanguage) _language.Focus();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (CurrentPage == SettingsPage.About) RefreshUpdateCard();   // [새 버전 확인] 의 결과 대화상자를 닫고 돌아왔을 때
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        BeginInvoke(() => { if (!IsDisposed) MinimumSize = MinimumFor(Screen.FromControl(this).WorkingArea); });   // 배율이 다른 모니터로 옮겼다
    }

    /// <summary>
    /// 처음 열 때: 마우스가 있는 모니터(트레이 아이콘을 누른 곳)의 가운데에 기본 크기로, 작업 영역(작업 표시줄 제외)을 넘지 않게.
    /// 언어를 바꿔 다시 연 창은 이전 창의 자리와 크기를 그대로 쓴다. 해상도가 낮으면 내용 영역이 스크롤된다.
    /// </summary>
    void Place()
    {
        var frame = Size - ClientSize;   // 제목 표시줄·테두리
        var area = (_restoreBounds is { } prev ? Screen.FromRectangle(prev) : Screen.FromPoint(Cursor.Position)).WorkingArea;
        MinimumSize = MinimumFor(area);
        Rectangle bounds;
        if (_restoreBounds is { } r) bounds = r;
        else
        {
            int gap = LogicalToDeviceUnits(8);
            // 작은 화면에서 창이 화면을 다 덮지 않게 작업 영역의 85% 까지만(UX-17). 그래도 최소 크기보다 작게는 하지 않는다.
            var want = new Size(LogicalToDeviceUnits(DefaultClient.Width), LogicalToDeviceUnits(DefaultClient.Height)) + frame;
            var cap = new Size((int)(area.Width * MaxAreaShare), (int)(area.Height * MaxAreaShare));
            want = new Size(Math.Max(MinimumSize.Width, Math.Min(want.Width, cap.Width)), Math.Max(MinimumSize.Height, Math.Min(want.Height, cap.Height)));
            var size = new Size(Math.Min(want.Width, area.Width - 2 * gap), Math.Min(want.Height, area.Height - 2 * gap));
            bounds = new Rectangle(area.Left + (area.Width - size.Width) / 2, area.Top + (area.Height - size.Height) / 2, size.Width, size.Height);
        }
        bounds.Width = Math.Min(bounds.Width, area.Width);
        bounds.Height = Math.Min(bounds.Height, area.Height);
        bounds.X = Math.Clamp(bounds.X, area.Left, area.Right - bounds.Width);
        bounds.Y = Math.Clamp(bounds.Y, area.Top, area.Bottom - bounds.Height);
        Bounds = bounds;
        if (_restoreMaximized) WindowState = FormWindowState.Maximized;
    }

    Size MinimumFor(Rectangle area)
    {
        var frame = Size - ClientSize;
        var min = new Size(LogicalToDeviceUnits(MinClient.Width), LogicalToDeviceUnits(MinClient.Height)) + frame;
        return new Size(Math.Min(min.Width, area.Width), Math.Min(min.Height, area.Height));
    }

    /// <summary>Ctrl+Tab·Ctrl+Shift+Tab(또는 Ctrl+PageDown·PageUp)으로 다음·이전 페이지. 단축키 입력칸에서는 그 키 조합을 입력으로 받는다.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        int step = keyData switch
        {
            Keys.Control | Keys.Tab or Keys.Control | Keys.PageDown => 1,
            Keys.Control | Keys.Shift | Keys.Tab or Keys.Control | Keys.PageUp => -1,
            _ => 0,
        };
        if (step != 0 && ActiveControl is not HotkeyBox)
        {
            _nav.SelectedIndex = (_nav.SelectedIndex + step + Pages.Length) % Pages.Length;
            _nav.Focus();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ── 화면 구성 ──
    // 창: 왼쪽 탐색 창(NavPane) + 오른쪽 내용(content). 내용은 위에 페이지 제목(PageHeader), 가운데 페이지(CardStack, 고른 것만 보임),
    // 아래에 늘 보이는 [확인]/[취소] 줄(CommandBar). Dock 은 나중에 추가한 것부터 자리를 잡으므로 채우는(Fill) 것을 먼저 넣는다.
    // 페이지 안의 카드는 CardStack 이 직접 쌓는다(SettingsControls.cs 설명 참고). 크기는 96 DPI 기준이고 고DPI 에서는 배율을 곱한다.
    void Build(SettingsPage page)
    {
        _nav = new NavList { TabIndex = 0 };
        _nav.SetItems(Pages.Select(p => new NavList.Item(p.glyph, Strings.Get("nav." + p.key))));
        var navPane = new NavPane(_nav, AppInfo.ProductName, $"v{AppVersion.Display}", new Font(Font, FontStyle.Bold))
        {
            Dock = DockStyle.Left, Width = NavWidth, TabIndex = 0,
        };

        // 저장은 바꿀 때마다 하므로 [확인]/[취소] 대신 [닫기]와 [되돌리기]. 닫기·X·Esc 는 모두 그대로 닫는다(되돌리지 않는다).
        // Enter 로 창을 닫지 않는다(AcceptButton 없음): 입력칸·타일에서 Enter 를 누르다 창이 닫히지 않게.
        var close = new AccentButton { Text = Strings.Get("settings.close"), Primary = true, AutoSize = true };
        close.Click += (_, _) => Close();
        _revert = new AccentButton { Text = Strings.Get("settings.revert"), AutoSize = true, Enabled = false };
        _revert.Click += (_, _) => Revert();
        _tips.SetToolTip(_revert, Strings.Get("settings.revert.tip"));
        CancelButton = close;
        _commands = new CommandBar(Strings.Get("settings.hint.clean"), close, _revert) { Dock = DockStyle.Bottom, Height = CommandHeight, TabIndex = 2 };

        _pages[(int)SettingsPage.Appearance] = BuildAppearancePage();
        _pages[(int)SettingsPage.Display] = BuildDisplayPage();
        _pages[(int)SettingsPage.General] = BuildGeneralPage();
        _pages[(int)SettingsPage.Excluded] = BuildExcludedPage();
        _pages[(int)SettingsPage.Missed] = BuildMissedPage();
        _pages[(int)SettingsPage.Experimental] = BuildExperimentalPage();
        _pages[(int)SettingsPage.About] = BuildAboutPage();

        _header = new PageHeader { Dock = DockStyle.Top };
        _content = new Panel { Dock = DockStyle.Fill, TabIndex = 1 };
        foreach (var p in _pages) { p.Dock = DockStyle.Fill; p.Visible = false; p.TabIndex = 1; _content.Controls.Add(p); }
        // 고정 미리보기는 페이지(Fill)보다 나중에, 제목보다 먼저 넣는다: 제목 바로 아래에 붙고 페이지가 그만큼 줄어든다.
        _previewHost.TabIndex = 0;
        _content.Controls.Add(_previewHost);
        _content.Controls.Add(_header);
        _content.Controls.Add(_commands);
        _content.Resize += (_, _) => PlacePreview();

        Controls.Add(_content);
        Controls.Add(navPane);

        _nav.SelectedIndex = (int)page;
        SelectPage();
        _nav.SelectedChanged += (_, _) => SelectPage();
    }

    /// <summary>탐색 목록에서 고른 페이지만 보이고, 제목과 설명을 그 페이지의 것으로 바꾼다. 새 페이지는 맨 위부터.</summary>
    void SelectPage()
    {
        int index = Math.Max(0, _nav.SelectedIndex);
        var key = Pages[index].key;
        _header.Text = Strings.Get("nav." + key);
        _header.Description = Strings.Get("page." + key + ".desc");
        for (int i = 0; i < _pages.Length; i++)
            if (i != index) _pages[i].Visible = false;
        var page = _pages[index];
        page.Visible = true;
        page.ScrollToTop();
        PlacePreview();
        page.PerformLayout();
        if (index == (int)SettingsPage.About) RefreshUpdateCard();
        if (index == (int)SettingsPage.Missed) ReloadMissed();
    }

    CardStack BuildAppearancePage()
    {
        var page = new CardStack();

        // 미리보기: 모양 설정은 모두 미리보기에 바로 반영되므로, 아래 카드를 스크롤해도 보이도록 페이지 제목 아래에 고정한다.
        // 창이 낮아 카드 자리가 모자라면 예전처럼 카드들 맨 위에 두고 함께 스크롤한다(PlacePreview). [접기]로 제목 줄만 남길 수 있다.
        _preview = new PreviewPanel { Height = PreviewHeight, Tag = "custom-paint" };
        _preview.Paint += (_, e) => PaintPreview(e.Graphics);
        _tips.SetToolTip(_preview, Strings.Get("preview.tip"));
        _previewToggle = new AccentButton { AutoSize = true };
        _previewToggle.Click += (_, _) => { _previewCollapsed = !_previewCollapsed; ApplyPreviewCollapsed(); PlacePreview(); };
        _previewCard = new SettingsCard
        {
            Glyph = Glyphs.Preview, Title = Strings.Get("group.preview"), CompactHeader = true, StretchBody = true, Action = _previewToggle,
        };
        ApplyPreviewCollapsed();
        _previewHost = new PinnedCardHost { Dock = DockStyle.Top };
        _previewHost.Controls.Add(_previewCard);

        // 처음 쓰는 사람을 위한 안내(UX-03). 첫 실행에 켜지고 [안내 닫기]로 꺼진다. 정보 페이지에서 다시 볼 수 있다.
        _startCard = BuildStartCard();
        page.Controls.Add(_startCard);

        page.Controls.Add(Section("section.themeShape"));
        // 테마: 배지 색·질감과 이 창의 색을 한 벌로 바꾼다. 타일에는 그 테마의 한/영 배지를 실제 렌더러로 그린다.
        // 다른 타일보다 크게: 테마마다 다른 질감(젤리 광택·파스텔)이 배지 크기에서 보여야 고를 수 있다.
        _theme = new TilePicker { TileSize = new Size(84, 64) };
        _theme.SetTiles(DesignThemes.All.Select(d => new TilePicker.Tile(d.Id, Strings.Get("theme." + d.Id), (gr, r, p) => DrawThemeTile(gr, r, d))));
        _theme.SelectedChanged += (_, _) => { if (_theme.SelectedValue is string id && id != _draft.Theme) ChooseTheme(DesignThemes.Get(id)); };
        page.Controls.Add(Card(Glyphs.Theme, "look.theme", body: _theme));

        // 배지 모양: 실제 렌더러로 그린 타일에서 고른다. 윗줄은 기본 모양, 아랫줄은 캐릭터. 둘 중 한 줄에서만 선택된다.
        // 두 줄이 왜 나뉘는지 보이도록 줄마다 작은 캡션("기본" / "캐릭터")을 단다.
        _style = new TilePicker { TileSize = new Size(68, 58), AccessibleName = Strings.Get("menu.style.basic") };
        _style.SetTiles(Labels.Styles.Select(s => new TilePicker.Tile(s.value, ShortStyle(s.value), (gr, r, p) => DrawStyleTile(gr, r, p, s.value))));
        _style.SelectedChanged += (_, _) =>
        {
            if (_style.SelectedValue is not BadgeStyle v) return;
            _draft.Style = v;
            _draft.Character = BadgeCharacters.None;
            _character.SelectedValue = null;
            SyncPlacementEnabled();
            Touch();
        };
        _character = new TilePicker { TileSize = new Size(68, 58), AccessibleName = Strings.Get("menu.style.characters") };
        _character.SetTiles(Labels.Characters.Select(c => new TilePicker.Tile(c.id, c.label, (gr, r, p) => DrawCharacterTile(gr, r, p, c.id))));
        _character.SelectedChanged += (_, _) =>
        {
            if (_character.SelectedValue is not string id) return;
            _draft.Character = id;
            _draft.Style = BadgeStyle.Pill;   // 구버전으로 되돌려도 둥근 배지로 보이게
            _style.SelectedValue = null;
            SyncPlacementEnabled();
            Touch();
        };
        page.Controls.Add(Card(Glyphs.Shape, "look.style",
            body: new VStack((Caption("menu.style.basic"), 4), (_style, 12), (Caption("menu.style.characters"), 4), (_character, 0))));

        _placement = new TilePicker { TileSize = new Size(68, 58) };
        _placement.SetTiles(Labels.Placements.Select(pl => new TilePicker.Tile(pl.value, ShortPlacement(pl.value), (gr, r, p) => DrawPlacementTile(gr, r, p, pl.value))));
        _placement.SelectedChanged += (_, _) => { if (_placement.SelectedValue is BadgePlacement v) { _draft.Placement = v; Touch(); } };
        page.Controls.Add(Card(Glyphs.Position, "look.placement", body: _placement));

        page.Controls.Add(Section("section.sizeColor"));
        // 크기·불투명도는 눈으로 맞추는 값이라 숫자 입력보다 슬라이더가 자연스럽다(Windows 설정 앱과 같은 방식).
        page.Controls.Add(Card(Glyphs.Size, "look.size", action: Slider(out _size, 50, 300, 5, 25, "%", v => { _draft.SizePercent = v; Touch(); })));
        // 가로·세로 길이: 크기(전체 배율)와 따로 몸통의 비율만 바꾼다. 100% 가 권장 치수라 값 옆에 "권장" 을 붙이고, 한 번에 되돌리는 단추를 둔다.
        var stretchReset = Button("look.stretch.reset", () => { _badgeWidth.Value = BadgeStretch.Recommended; _badgeHeight.Value = BadgeStretch.Recommended; });
        page.Controls.Add(Card(Glyphs.Stretch, "look.stretch", action: stretchReset, body: new VStack(
            (SubCard("look.width", StretchSlider(out _badgeWidth, v => { _draft.BadgeWidthPercent = v; Touch(); })), 0),
            (SubCard("look.height", StretchSlider(out _badgeHeight, v => { _draft.BadgeHeightPercent = v; Touch(); })), 0))));
        page.Controls.Add(Card(Glyphs.Opacity, "look.opacity", action: Slider(out _opacity, 30, 100, 5, 10, "%", v => { _draft.OpacityPercent = v; Touch(); })));
        page.Controls.Add(Card(Glyphs.Color, "look.hangulColor", body: Swatches(out _hangulColor, out _hangulHex, v => _draft.HangulColor = v)));
        page.Controls.Add(Card(Glyphs.Color, "look.englishColor", body: Swatches(out _englishColor, out _englishHex, v => _draft.EnglishColor = v)));
        _tips.SetToolTip(_hangulColor, Strings.Get("look.swatch.tip"));
        _tips.SetToolTip(_englishColor, Strings.Get("look.swatch.tip"));
        if (SystemInformation.HighContrast)   // 배지는 시스템 색(BadgeTheme.From). 견본은 그대로 저장되고 고대비를 끄면 쓰인다
            page.Controls.Add(Note(Strings.Get("look.highContrastNote")));
        return page;
    }

    CardStack BuildDisplayPage()
    {
        var page = new CardStack();

        // 표시 방식: "배지가 글자를 가려요" 의 답이라 눈에 띄어야 한다. 고르기 상자 대신 그림과 한 줄 설명이 있는 타일(UX-07).
        _visibility = new TilePicker { TileSize = new Size(160, 96), AccessibleName = Mnemonic.Plain(Strings.Get("look.visibility")) };
        _visibility.SetTiles(Labels.Visibilities.Select(v => new TilePicker.Tile(v.value, v.label, (gr, r, p) => DrawVisibilityTile(gr, r, p, v.value))));
        _visibility.SelectedChanged += (_, _) => { if (_visibility.SelectedValue is string v && v != _draft.Visibility) { _draft.Visibility = v; Touch(); } };
        page.Controls.Add(Card(Glyphs.Visibility, "look.visibility", body: _visibility));

        _animate = Toggle(v => { _draft.Animate = v; Touch(); });
        page.Controls.Add(Card(Glyphs.Animation, "look.animate", action: _animate));

        // 특수 키 표시: 한 카드 안에 하위 행 넷(UX-08). 요약 줄은 지금 켜진 기호(▁ ▲ ■)를 보여 주어 범례를 겸한다(UX-11).
        // Shift 는 Caps Lock 표시가, "누르는 즉시" 는 둘 다 켜져 있어야 의미가 있다(꺼져 있으면 흐리게, 값은 남는다). 들여쓰기는 "누르는 즉시" 한 단계뿐.
        _capsLock = Toggle(v => { _draft.ShowCapsLock = v; SyncShiftEnabled(); Touch(); });
        _shiftHold = Toggle(v => { _draft.ShowShiftHold = v; SyncShiftEnabled(); Touch(); });
        _shiftNow = Toggle(v => { _draft.ShowShiftImmediately = v; Touch(); });
        _insert = Toggle(v => { _draft.ShowInsert = v; Touch(); });
        var shiftNow = SubCard("look.shiftNow", _shiftNow);
        shiftNow.Indent = 1;
        _keysCard = Card(Glyphs.Keyboard, "look.keys",
            body: new VStack((SubCard("look.capsLock", _capsLock), 0), (SubCard("look.shiftHold", _shiftHold), 0), (shiftNow, 0), (SubCard("look.insert", _insert), 0)));
        page.Controls.Add(_keysCard);

        page.Controls.Add(Section("section.hideTray"));
        _fullscreen = Toggle(v => { _draft.HideOnFullscreen = v; Touch(); });
        page.Controls.Add(Card(Glyphs.FullScreen, "behavior.fullscreen", action: _fullscreen));
        _trayStateBox = Toggle(v => { _draft.TrayShowsState = v; Touch(); });
        page.Controls.Add(Card(Glyphs.Tray, "behavior.trayState", action: _trayStateBox));
        return page;
    }

    CardStack BuildGeneralPage()
    {
        var page = new CardStack();

        page.Controls.Add(Section("section.startup"));
        // 자동 시작도 바로 반영한다(레지스트리). 실패하면 토글을 되돌리고 알린다.
        _autostartBox = Toggle(SetAutostart);
        page.Controls.Add(Card(Glyphs.Power, "behavior.autostart", action: _autostartBox));

        // 단축키: 키 조합을 받는 입력칸 + 켜기/끄기.
        _hotkeyBox = new HotkeyBox { AccessibleName = Mnemonic.Plain(Strings.Get("behavior.hotkey")) };
        _hotkeyBox.HotkeyChanged += spec => { _draft.Hotkey = spec.ToString(); Touch(); };
        _tips.SetToolTip(_hotkeyBox, Strings.Get("behavior.hotkey.tip"));
        _hotkey = Toggle(v => { _draft.HotkeyEnabled = v; _hotkeyBox.Enabled = v; Touch(); });
        _hotkey.AccessibleName = Mnemonic.Plain(Strings.Get("behavior.hotkey"));
        var hotkeyFrame = new InputFrame(_hotkeyBox) { Width = 170, Margin = new Padding(0, 0, 16, 0) };
        page.Controls.Add(Card(Glyphs.Keyboard, "behavior.hotkey", action: Row(hotkeyFrame, _hotkey)));

        page.Controls.Add(Section("section.updatesLanguage"));
        _updates = Toggle(v => { _draft.CheckForUpdates = v; Touch(); });
        page.Controls.Add(Card(Glyphs.Update, "behavior.updates", action: _updates));
        _language = Combo(200, Labels.Languages.Select(l => l.label), i => { _draft.Language = Labels.Languages[i].value; Touch(); });
        page.Controls.Add(Card(Glyphs.Language, "behavior.language", action: _language));

        page.Controls.Add(Section("section.advanced"));
        // 반응 속도(UX-14): ms 슬라이더 대신 세 단계. 설정 파일에 다른 값이 있으면 "사용자 지정 (N ms)" 로 보이고 그대로 둔다.
        _poll = Combo(220, Array.Empty<string>(), i => { if (i < PollPresets.Length && _draft.PollIntervalMs != PollPresets[i]) { _draft.PollIntervalMs = PollPresets[i]; Touch(); } });
        page.Controls.Add(Card(Glyphs.Clock, "behavior.poll", action: _poll));

        page.Controls.Add(Section("section.manage"));
        // 내보내기·가져오기: 다른 PC 로 설정을 옮긴다. 가져온 값은 초안에만 채우므로 [확인] 해야 저장되고 [취소] 하면 되돌아간다.
        var import = Button("settings.import", ImportSettings);
        var export = Button("settings.export", ExportSettings);
        import.Margin = new Padding(0, 0, 8, 0);
        _tips.SetToolTip(import, Strings.Get("settings.import.tip"));
        _tips.SetToolTip(export, Strings.Get("settings.export.tip"));
        page.Controls.Add(Card(Glyphs.Save, "settings.backup", action: Row(import, export)));
        page.Controls.Add(Card(Glyphs.Reset, "settings.resetTitle", action: Button("settings.reset", ResetToDefaults)));
        return page;
    }

    CardStack BuildExcludedPage()
    {
        var page = _excludePage = new CardStack();

        // 이름을 직접 쓰거나(Enter 로 추가) 오른쪽 단추(Alt+↓)로 실행 중인 앱 목록을 펼쳐 고른다. 쓰는 동안 실행 중인 앱 이름을 자동 완성한다.
        _excludeInput = new InputTextBox
        {
            AccessibleName = Strings.Get("exclude.addTitle"), PlaceholderText = Strings.Get("exclude.placeholder"),
            AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.CustomSource,
        };
        _excludeInput.GotFocus += (_, _) => { _excludeInput.AutoCompleteCustomSource.Clear(); _excludeInput.AutoCompleteCustomSource.AddRange(RunningAppNames()); };
        _excludeInput.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { AddExcluded(); e.Handled = true; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.F4 || (e.Alt && e.KeyCode == Keys.Down)) { ShowRunningApps(); e.Handled = true; e.SuppressKeyPress = true; }
        };
        _tips.SetToolTip(_excludeInput, Strings.Get("exclude.new.tip"));
        var pick = new GlyphButton { Glyph = "\uE70D", AccessibleName = Strings.Get("exclude.running") };
        pick.Click += (_, _) => ShowRunningApps();
        _tips.SetToolTip(pick, Strings.Get("exclude.running"));
        _excludeFrame = new InputFrame(_excludeInput, pick) { Width = 280, Margin = new Padding(0, 0, 8, 0) };
        var add = Button("exclude.add", AddExcluded);
        add.Margin = Padding.Empty;
        page.Controls.Add(Card(Glyphs.Add, "exclude.addTitle", body: Row(_excludeFrame, add)));

        // 자주 제외하는 앱(UX-15): 원격 데스크톱·가상 머신은 안쪽 Windows 가 따로 배지를 띄우므로 바깥 배지와 겹친다. 누르면 바로 넣는다.
        foreach (var (name, key) in Suggestions)
        {
            string app = name;
            var chip = new AccentButton { Text = app, AutoSize = true, AccessibleName = Strings.Format("exclude.suggest.name", app, Strings.Get(key)) };
            chip.Click += (_, _) => { _excludeInput.Text = app; AddExcluded(); };
            _tips.SetToolTip(chip, Strings.Get(key));
            _suggestChips.Add(chip);
        }
        _suggestCard = Card(Glyphs.Apps, "exclude.suggest", body: _suggestRow);
        page.Controls.Add(_suggestCard);

        // 제외한 앱: 하나에 카드 하나, 오른쪽에 [삭제]. 목록은 ReloadExcluded 가 다시 만든다.
        _excludeHeader = Section("exclude.listHeader");
        page.Controls.Add(_excludeHeader);
        return page;
    }

    /// <summary>
    /// "배지가 안 뜬 앱": 켜고 끄기, 목록 복사·지우기, 찾은 앱(앱마다 카드 한 장, 까닭과 해결 방법은 "자세히" 로 펼친다).
    /// 목록은 트레이 프로그램이 모으고(<see cref="MissedAppTracker"/>) <see cref="ReloadMissed"/> 가 카드를 다시 만든다.
    /// </summary>
    CardStack BuildMissedPage()
    {
        var page = _missedPage = new CardStack();
        _trackMissed = Toggle(v =>
        {
            _draft.TrackMissedApps = v;
            Touch();                                   // 끄면 트레이 프로그램이 모은 목록을 지운다(BadgeForm.OnSettingsChanged)
            if (!_loading) ReloadMissed(force: true);  // "꺼져 있습니다" ↔ "아직 찾은 앱이 없습니다"
        });
        page.Controls.Add(Card(Glyphs.Search, "missed.track", action: _trackMissed));

        _missedCopy = Button("missed.copy", CopyMissed);
        _missedCopy.Margin = new Padding(0, 0, 8, 0);
        _missedClear = Button("missed.clear", ClearMissed);
        _missedClear.Margin = Padding.Empty;
        _missedCard = Card(Glyphs.Copy, "missed.manage", action: Row(_missedCopy, _missedClear));
        page.Controls.Add(_missedCard);

        _missedHeader = Section("missed.listHeader");
        page.Controls.Add(_missedHeader);
        return page;
    }

    CardStack BuildAboutPage()
    {
        var page = new CardStack();

        Bitmap appIcon;
        using (var big = new Icon(Icons.App, 128, 128)) appIcon = big.ToBitmap();   // 큰 프레임을 줄여 그려 고DPI 에서도 또렷하게
        page.Controls.Add(new SettingsCard
        {
            Picture = appIcon, PictureSize = 48, Title = Strings.Get("app.name"), Description = Strings.Get("app.tagline"),
            Action = new VersionChip { Text = $"v{AppVersion.Display}" },
        });

        var check = new AccentButton { Text = Strings.Get("about.checkUpdates"), AutoSize = true };
        check.Click += (_, _) => _checkUpdates();
        _updateCard = new SettingsCard { Glyph = Glyphs.Update, Title = Strings.Get("about.update"), Action = check };
        page.Controls.Add(_updateCard);

        page.Controls.Add(Section("section.links"));
        page.Controls.Add(Link(Glyphs.Download, "about.releases", () => AboutInfo.Open(AppInfo.ReleasesUrl)));
        page.Controls.Add(Link(Glyphs.Link, "about.repo", () => AboutInfo.Open(AppInfo.RepoUrl)));

        page.Controls.Add(Section("section.troubleshoot"));
        page.Controls.Add(Link(Glyphs.Folder, "about.settingsDir", () => AboutInfo.OpenFolder(_paths.SettingsDir)));
        page.Controls.Add(Link(Glyphs.Folder, "about.logDir", () => AboutInfo.OpenFolder(_paths.LogDir)));
        // 진단 정보: 이슈에 붙여 넣으면 재현 환경을 바로 알 수 있다.
        _diagCard = Link(Glyphs.Copy, "about.copyDiag", CopyDiagnostics, trailing: "");
        page.Controls.Add(_diagCard);
        page.Controls.Add(Link(Glyphs.Search, "about.missed", () => ShowPage(SettingsPage.Missed), trailing: ""));
        page.Controls.Add(Link(Glyphs.Start, "about.startAgain", ShowStartAgain, trailing: ""));

        page.Controls.Add(Note(Strings.Get("about.license")));
        return page;
    }

    /// <summary>"시작하기" 카드: 한/영 키로 확인해 보기, 숨은 트레이 아이콘 꺼내기, 잠깐 끄는 단축키, 저장 방식.</summary>
    SettingsCard BuildStartCard()
    {
        var taskbar = Button("start.taskbar", () => AboutInfo.Open(AppInfo.TaskbarSettingsUri));
        taskbar.Margin = new Padding(0, 0, 8, 0);
        _tips.SetToolTip(taskbar, Strings.Get("start.taskbar.tip"));
        var dismiss = Button("start.dismiss", DismissStart);
        dismiss.Margin = Padding.Empty;
        return new SettingsCard
        {
            Glyph = Glyphs.Start, Title = Strings.Get("start.title"), Description = StartText(), Body = Row(taskbar, dismiss),
            Visible = _live.ShowOnboarding,
        };
    }

    string StartText() => Strings.Format("start.desc", _draft.HotkeyEnabled ? _draft.Hotkey : Strings.Get("start.noHotkey"));

    /// <summary>[안내 닫기]: 카드를 숨기고 다시 띄우지 않게 저장한다. 포커스는 다음 항목(테마)으로.</summary>
    void DismissStart()
    {
        _live.ShowOnboarding = _draft.ShowOnboarding = false;
        _startCard.Visible = false;
        _theme.Focus();
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    /// <summary>정보 페이지의 "시작 안내 다시 보기": 카드를 다시 켜고 모양 페이지 맨 위로 간다.</summary>
    void ShowStartAgain()
    {
        _live.ShowOnboarding = _draft.ShowOnboarding = true;
        _startCard.Description = StartText();
        _startCard.Visible = true;
        ShowPage(SettingsPage.Appearance);
        _pages[(int)SettingsPage.Appearance].ScrollToTop();
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    /// <summary>
    /// 실험 기능: 아직 다듬는 중인 커서 관련 기능. 모두 기본 꺼짐이고, 하위 옵션은 위 옵션이 켜져 있어야 고를 수 있다.
    /// </summary>
    CardStack BuildExperimentalPage()
    {
        var page = new CardStack();

        page.Controls.Add(Section("section.exp.caret"));
        // 커서 소나: [보기] 를 누르면 그 단추 둘레에서 한 번 재생해 어떤 모습인지 바로 본다.
        AccentButton? preview = null;
        preview = Button("exp.sonar.preview", () => _experiments.PreviewSonar(preview!.RectangleToScreen(preview.ClientRectangle)));
        preview.Margin = new Padding(0, 0, 16, 0);
        _tips.SetToolTip(preview, Strings.Get("exp.sonar.preview.tip"));
        _sonar = Toggle(v => { _draft.CaretSonar = v; SyncExperimentalEnabled(); Touch(); });
        page.Controls.Add(Card(Glyphs.Sonar, "exp.sonar", action: Row(preview, _sonar)));

        _sonarHotkeyBox = new HotkeyBox { AccessibleName = Mnemonic.Plain(Strings.Get("exp.sonarHotkey")) };
        _sonarHotkeyBox.HotkeyChanged += spec => { _draft.CaretSonarHotkey = spec.ToString(); Touch(); };
        _tips.SetToolTip(_sonarHotkeyBox, Strings.Get("behavior.hotkey.tip"));
        var hotkey = Card(Glyphs.Keyboard, "exp.sonarHotkey", action: new InputFrame(_sonarHotkeyBox) { Width = 170, Margin = Padding.Empty });
        hotkey.Indent = 1;
        page.Controls.Add(hotkey);

        _sonarSwitch = Toggle(v => { _draft.CaretSonarOnSwitch = v; Touch(); });
        var onSwitch = Card(Glyphs.Switch, "exp.sonarOnSwitch", action: _sonarSwitch);
        onSwitch.Indent = 1;
        page.Controls.Add(onSwitch);

        _herdrCaret = Toggle(v => { _draft.HerdrScreenCaret = v; Touch(); });
        page.Controls.Add(Card(Glyphs.Preview, "exp.herdrCaret", action: _herdrCaret));

        page.Controls.Add(Section("section.exp.typing"));
        _keepMode = Toggle(v => { _draft.KeepImeMode = v; Touch(); });
        page.Controls.Add(Card(Glyphs.InputMode, "exp.keepMode", action: _keepMode));

        _selection = Toggle(v => { _draft.ShowSelection = v; Touch(); });
        page.Controls.Add(Card(Glyphs.Selection, "exp.selection", action: _selection));

        // 경고 말풍선은 실제 상황(비밀번호 칸·포커스 뺏김)을 만들어야 볼 수 있어, [보기] 로 그 모습을 미리 보여 준다(VW-06).
        _password = Toggle(v => { _draft.PasswordWarning = v; Touch(); });
        page.Controls.Add(Card(Glyphs.Lock, "exp.password", action: Row(CalloutPreviewButton("exp.password.preview", CalloutPreview.Password), _password)));

        _focusSteal = Toggle(v => { _draft.FocusStealWarning = v; Touch(); });
        page.Controls.Add(Card(Glyphs.Shield, "exp.focusSteal", action: Row(CalloutPreviewButton("exp.focusSteal.preview", CalloutPreview.FocusSteal), _focusSteal)));

        // 경고 말풍선 크기: 자동(배지 크기를 따름) 또는 직접 고른 비율. 바꾼 뒤 위의 [보기] 로 바로 확인한다.
        _calloutSize = Combo(200, Array.Empty<string>(), i =>
        {
            int pct = i < _calloutSizeValues.Count ? _calloutSizeValues[i] : CalloutStyle.AutoSize;
            if (_draft.CalloutSizePercent != pct) { _draft.CalloutSizePercent = pct; Touch(); }
        });
        _calloutSize.AccessibleName = Mnemonic.Plain(Strings.Get("exp.calloutSize"));
        page.Controls.Add(Card(Glyphs.Size, "exp.calloutSize", action: _calloutSize));
        return page;
    }

    /// <summary>말풍선 크기 고르기 상자의 항목 순서대로의 값(%). 0 은 자동.</summary>
    readonly List<int> _calloutSizeValues = new();

    /// <summary>말풍선 크기 고르기 상자를 채운다. 프리셋에 없는 값(설정 파일에서 고친 값)이면 맨 끝에 더해 고른다.</summary>
    void FillCalloutSize()
    {
        _calloutSizeValues.Clear();
        _calloutSizeValues.AddRange(CalloutStyle.SizePresets);
        if (!_calloutSizeValues.Contains(_draft.CalloutSizePercent)) _calloutSizeValues.Add(_draft.CalloutSizePercent);
        _calloutSize.SetItems(_calloutSizeValues.Select(v => v == CalloutStyle.AutoSize ? Strings.Get("exp.calloutSize.auto") : $"{v}%"));
        _calloutSize.SelectedIndex = _calloutSizeValues.IndexOf(_draft.CalloutSizePercent);
        _calloutSize.Invalidate();
    }

    /// <summary>경고 말풍선 [보기] 단추. 누르면 단추 아래에 그 말풍선을 한 번 띄운다.</summary>
    AccentButton CalloutPreviewButton(string key, CalloutPreview which)
    {
        AccentButton? button = null;
        button = Button(key, () => _experiments.PreviewCallout(which, button!.RectangleToScreen(button.ClientRectangle)));
        button.Margin = new Padding(0, 0, 16, 0);
        _tips.SetToolTip(button, Strings.Get(key + ".tip"));
        return button;
    }

    /// <summary>실험 기능의 하위 옵션을 위 옵션에 맞춰 켜고 끈다(흐리게). 꺼 둔 하위 옵션의 값은 그대로 남는다.</summary>
    void SyncExperimentalEnabled()
    {
        if (_sonarHotkeyBox is not null) _sonarHotkeyBox.Enabled = _draft.CaretSonar;
        if (_sonarSwitch is not null) _sonarSwitch.Enabled = _draft.CaretSonar;
    }

    /// <summary>"정보" 페이지의 업데이트 카드 설명: 마지막으로 확인한 시각.</summary>
    void RefreshUpdateCard()
    {
        var last = _live.LastUpdateCheckUtc;
        _updateCard.Description = last is { } t
            ? Strings.Format("about.lastCheck", t.ToLocalTime().ToString("yyyy-MM-dd HH:mm"))
            : Strings.Get("about.neverChecked");
    }

    void CopyDiagnostics()
    {
        try
        {
            Clipboard.SetText(AboutInfo.Diagnostics(_paths, _live, DeviceDpi, _missed.List()));
            _diagCard.Description = Strings.Get("about.copied");
            _copiedTimer.Stop();
            _copiedTimer.Start();
        }
        catch (Exception ex) { Log.Error("clipboard failed", ex); }
    }

    void ResetToDefaults()
    {
        // 고른 테마는 그대로 두고, 나머지와 배지 색을 그 테마의 기본값으로.
        var design = DesignThemes.Get(_draft.Theme);
        _draft.CopyFrom(new Settings { Theme = design.Id, HangulColor = design.HangulColor, EnglishColor = design.EnglishColor });
        LoadDraftIntoControls();
    }

    // ── 제외 앱 ──
    /// <summary>제외 앱 카드들을 초안의 목록으로 다시 만든다. 목록은 초안(_draft)의 List 를 매번 읽는다("기본값 복원" 이 List 인스턴스를 바꾼다).</summary>
    void ReloadExcluded()
    {
        var page = _excludePage;
        page.SuspendLayout();
        foreach (var c in _excludeRows) { page.Controls.Remove(c); c.Dispose(); }
        _excludeRows.Clear();
        var items = _draft.ExcludedProcesses;
        _excludeHeader.Text = Strings.Format("exclude.listHeader", items.Count);
        // 추천 칩: 이미 넣은 앱은 빼고, 다 넣었으면 카드째 숨긴다.
        _suggestRow.Controls.Clear();
        foreach (var chip in _suggestChips)
            if (!items.Any(x => string.Equals(ProcessFilter.Normalize(x), ProcessFilter.Normalize(chip.Text), StringComparison.OrdinalIgnoreCase)))
                _suggestRow.Controls.Add(chip);
        _suggestCard.Visible = _suggestRow.Controls.Count > 0;
        if (items.Count == 0) _excludeRows.Add(Note(Strings.Get("exclude.empty")));
        foreach (var name in items)
        {
            string item = name;
            var remove = new AccentButton { Text = Strings.Get("exclude.removeItem"), AutoSize = true, AccessibleName = Strings.Format("exclude.removeItem.name", name) };
            // 눌린 버튼이 든 카드를 지우므로 클릭 처리가 끝난 뒤에 지운다.
            remove.Click += (_, _) => BeginInvoke(() => RemoveExcluded(item));
            _excludeRows.Add(new SettingsCard
            {
                Glyph = Glyphs.Apps, Title = name.Replace("&", "&&"),
                Description = name.EndsWith('*') ? Strings.Format("exclude.prefix", name.TrimEnd('*')) : "",
                Action = remove,
            });
        }
        foreach (var c in _excludeRows) page.Controls.Add(c);
        page.ResumeLayout(true);
        if (IsHandleCreated) Theme.Apply(this);   // 새로 만든 카드에 색을 입힌다(처음에는 생성자 끝에서 칠한다)
    }

    void AddExcluded()
    {
        string name = _excludeInput.Text.Trim();
        if (name.Length == 0) return;
        var items = _draft.ExcludedProcesses;
        if (!items.Any(x => string.Equals(ProcessFilter.Normalize(x), ProcessFilter.Normalize(name), StringComparison.OrdinalIgnoreCase)))
        {
            items.Add(name);
            Touch();
            ReloadExcluded();
        }
        _excludeInput.Text = "";
        _excludeInput.Focus();
    }

    void RemoveExcluded(string name)
    {
        if (IsDisposed) return;
        var items = _draft.ExcludedProcesses;
        int i = items.IndexOf(name);
        if (i < 0) return;
        items.RemoveAt(i);
        Touch();
        ReloadExcluded();
        // 키보드로 지우던 사람이 이어서 지울 수 있게 같은 자리의 다음 항목으로, 없으면 입력칸으로.
        var next = _excludeRows.OfType<SettingsCard>().ElementAtOrDefault(Math.Min(i, items.Count - 1))?.Action;
        (next ?? _excludeInput).Focus();
    }

    // ── 배지가 안 뜬 앱 ──
    /// <summary>찾은 앱 카드들을 다시 만든다. 목록이 그대로면(<see cref="MissedAppTracker.Version"/>) 건드리지 않는다(포커스·스크롤 유지).</summary>
    void ReloadMissed(bool force = false)
    {
        if (IsDisposed || (!force && _missed.Version == _missedVersion)) return;
        _missedVersion = _missed.Version;
        var apps = _missed.List();
        var page = _missedPage;
        page.SuspendLayout();
        foreach (var c in _missedRows) { page.Controls.Remove(c); c.Dispose(); }
        _missedRows.Clear();
        _missedHeader.Text = Strings.Format("missed.listHeader", apps.Count);
        _missedCopy.Enabled = _missedClear.Enabled = apps.Count > 0;
        if (apps.Count == 0) _missedRows.Add(Note(Strings.Get(_draft.TrackMissedApps ? "missed.empty" : "missed.off")));
        foreach (var app in apps)
        {
            string name = app.Process;
            var ignore = new AccentButton { Text = Strings.Get("missed.ignore"), AutoSize = true, AccessibleName = Strings.Format("missed.ignore.name", name) };
            // 눌린 버튼이 든 카드를 지우므로 클릭 처리가 끝난 뒤에 지운다.
            ignore.Click += (_, _) => BeginInvoke(() => IgnoreMissed(name));
            _tips.SetToolTip(ignore, Strings.Get("missed.ignore.tip"));
            _missedRows.Add(new SettingsCard
            {
                Glyph = ReasonGlyph(app.Reason), Title = name.Replace("&", "&&"),
                Description = Strings.Format("missed.item", Strings.Get("missed.reason." + app.Reason),
                    Strings.Get(app.NeverShown ? "missed.never" : "missed.partial"), app.LastMissed.ToString("t", CultureInfo.CurrentCulture)),
                Details = Strings.Get("missed.reason." + app.Reason + ".details"),
                Action = ignore,
            });
        }
        foreach (var c in _missedRows) page.Controls.Add(c);
        page.ResumeLayout(true);
        if (IsHandleCreated) Theme.Apply(this);   // 새로 만든 카드에 색을 입힌다(처음에는 생성자 끝에서 칠한다)
    }

    /// <summary>까닭마다 카드 아이콘.</summary>
    static string ReasonGlyph(string reason) => reason switch
    {
        MissReason.Elevated => Glyphs.Admin,
        MissReason.Slow => Glyphs.Clock,
        MissReason.ImeUnknown => Glyphs.InputMode,
        MissReason.Fullscreen => Glyphs.FullScreen,
        _ => Glyphs.Insert,   // 커서 위치를 알 수 없음(글자 칸 + 커서 모양)
    };

    void IgnoreMissed(string name)
    {
        if (IsDisposed) return;
        int i = _missed.List().Select(a => a.Process).ToList().IndexOf(name);
        _missed.Ignore(name);
        ReloadMissed();
        // 키보드로 빼던 사람이 이어서 뺄 수 있게 같은 자리의 다음 항목으로, 없으면 켜고 끄기로.
        var cards = _missedRows.OfType<SettingsCard>().ToList();
        var next = cards.Count == 0 ? null : cards[Math.Clamp(i, 0, cards.Count - 1)].Action;
        (next ?? _trackMissed).Focus();
    }

    void ClearMissed()
    {
        _missed.Clear();
        ReloadMissed(force: true);
        _trackMissed.Focus();
    }

    void CopyMissed()
    {
        try
        {
            Clipboard.SetText(AboutInfo.MissedReport(_missed.List()));
            _missedCard.Description = Strings.Get("about.copied");
            _copiedTimer.Stop();
            _copiedTimer.Start();
        }
        catch (Exception ex) { Log.Error("clipboard failed", ex); }
    }

    /// <summary>
    /// 추천 칩: 안쪽에서 따로 배지가 뜨는 원격 데스크톱·가상 머신 창(프로세스 이름, 설명 문구 키).
    /// </summary>
    static readonly (string name, string key)[] Suggestions =
    {
        ("mstsc", "exclude.suggest.mstsc"), ("msrdc", "exclude.suggest.msrdc"), ("vmconnect", "exclude.suggest.vmconnect"),
        ("vmware-vmx", "exclude.suggest.vmware"), ("VirtualBoxVM", "exclude.suggest.virtualbox"),
    };

    /// <summary>반응 속도 세 단계(ms)와 문구 키. 순서가 고르기 상자의 순서다.</summary>
    static readonly int[] PollPresets = { 50, 100, 250 };
    static readonly string[] PollKeys = { "poll.fast", "poll.normal", "poll.saver" };

    /// <summary>반응 속도 고르기 상자를 채운다. 세 단계에 없는 값(설정 파일에서 고친 값)이면 맨 끝에 "사용자 지정 (N ms)" 을 더해 고른다.</summary>
    void FillPoll()
    {
        var items = PollKeys.Select(Strings.Get).ToList();
        int i = Array.IndexOf(PollPresets, _draft.PollIntervalMs);
        if (i < 0) { items.Add(Strings.Format("poll.custom", _draft.PollIntervalMs)); i = items.Count - 1; }
        _poll.SetItems(items);
        _poll.SelectedIndex = i;
        _poll.Invalidate();
    }

    /// <summary>실행 중인 앱 목록을 펼친다. 고르면 바로 제외 목록에 넣는다.</summary>
    void ShowRunningApps()
    {
        var names = RunningAppNames()
            .Where(n => !_draft.ExcludedProcesses.Any(x => string.Equals(ProcessFilter.Normalize(x), ProcessFilter.Normalize(n), StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        if (names.Length == 0) return;
        _appsMenu?.Dispose();
        var menu = _appsMenu = new ContextMenuStrip
        {
            Renderer = Theme.CreateMenuRenderer(), ShowImageMargin = false, Font = Font, MinimumSize = new Size(_excludeFrame.Width, 0),
        };
        foreach (var n in names)
        {
            string name = n;
            var item = new ToolStripMenuItem(name.Replace("&", "&&"));
            item.Click += (_, _) => { _excludeInput.Text = name; AddExcluded(); };
            menu.Items.Add(item);
        }
        menu.Opened += (_, _) => Theme.RoundCorners(menu.Handle);
        menu.Show(_excludeFrame, new Point(0, _excludeFrame.Height + LogicalToDeviceUnits(2)));
    }

    /// <summary>창이 있는 실행 중인 앱의 프로세스 이름(이 프로그램 제외), 이름순.</summary>
    static string[] RunningAppNames()
    {
        System.Diagnostics.Process[]? procs = null;
        try
        {
            procs = System.Diagnostics.Process.GetProcesses();
            return procs
                .Where(p => { try { return p.MainWindowHandle != IntPtr.Zero; } catch { return false; } })   // 창이 있는 앱만
                .Select(p => p.ProcessName)
                .Where(n => !string.Equals(n, AppInfo.ProductName, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch (Exception ex) { Log.Error("list running apps failed", ex); return Array.Empty<string>(); }
        finally { if (procs is not null) foreach (var p in procs) p.Dispose(); }
    }

    void ExportSettings()
    {
        using var dlg = new SaveFileDialog
        {
            Filter = Strings.Get("settings.fileFilter"), DefaultExt = "json", AddExtension = true,
            FileName = "ImeBadge-settings.json", OverwritePrompt = true,
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            SettingsStore.Export(_draft, dlg.FileName);
            Log.Write($"settings exported: {dlg.FileName}");
            Dialogs.Info(Strings.Get("settings.exported"), dlg.FileName);
        }
        catch (Exception ex)
        {
            Log.Error("settings export failed", ex);
            Dialogs.Warning(Strings.Get("settings.exportFailed"), ex.Message);
        }
    }

    void ImportSettings()
    {
        using var dlg = new OpenFileDialog { Filter = Strings.Get("settings.fileFilter"), CheckFileExists = true };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        Settings imported;
        try { imported = SettingsStore.Import(dlg.FileName); }
        catch (InvalidDataException ex)
        {
            Log.Error("settings import: not a settings file", ex);
            Dialogs.Warning(Strings.Get("settings.importFailed"), Strings.Get("settings.importInvalid"));
            return;
        }
        catch (Exception ex)
        {
            Log.Error("settings import failed", ex);
            Dialogs.Warning(Strings.Get("settings.importFailed"), ex.Message);
            return;
        }
        // 이 PC 의 업데이트 기록은 그대로 둔다(내보낼 때도 빼지만, 손으로 만든 파일일 수도 있다).
        imported.LastUpdateCheckUtc = _draft.LastUpdateCheckUtc;
        imported.SkippedUpdateTag = _draft.SkippedUpdateTag;
        _draft.CopyFrom(imported);
        LoadDraftIntoControls();
        Log.Write($"settings imported: {dlg.FileName}");
        Dialogs.Info(Strings.Get("settings.imported"), Strings.Get("settings.imported.text"));
    }

    // ── 타일 그리기 ──
    /// <summary>밑줄 모양은 위치와 상관없이 caret 바로 아래에 붙으므로(BadgeLayout) 위치 타일을 끈다. 고른 위치는 그대로 남는다.</summary>
    void SyncPlacementEnabled()
    {
        if (_placement is not null) _placement.Enabled = _draft.Style != BadgeStyle.Underline;
    }

    /// <summary>
    /// 하위 옵션을 위 옵션에 맞춰 켜고 끈다(흐리게). Shift 표시는 Caps Lock 표시가, "누르는 즉시 표시" 는 둘 다 켜져 있어야 의미가 있다.
    /// 꺼 둔 하위 옵션의 값은 그대로 남아 위 옵션을 다시 켜면 쓰인다.
    /// </summary>
    void SyncShiftEnabled()
    {
        if (_shiftHold is not null) _shiftHold.Enabled = _draft.ShowCapsLock;
        if (_shiftNow is not null) _shiftNow.Enabled = _draft.ShowCapsLock && _draft.ShowShiftHold;
    }

    static string ShortStyle(BadgeStyle s) => Strings.Get(s switch
    {
        BadgeStyle.Box => "style.short.box", BadgeStyle.Pill => "style.short.pill", BadgeStyle.Dot => "style.short.dot",
        BadgeStyle.Underline => "style.short.underline", _ => "style.short.dotFlash",
    });

    static string ShortPlacement(BadgePlacement p) => Strings.Get(p switch
    {
        BadgePlacement.AboveRight => "place.short.aboveRight", BadgePlacement.BelowRight => "place.short.belowRight",
        BadgePlacement.AboveLeft => "place.short.aboveLeft", BadgePlacement.BelowLeft => "place.short.belowLeft",
        BadgePlacement.Above => "place.short.above", _ => "place.short.below",
    });

    /// <summary>테마 타일: 그 테마의 창 바탕 위에 한글·영문 배지를 나란히(테마 기본색, 실제 렌더러).</summary>
    void DrawThemeTile(Graphics g, RectangleF r, DesignTheme design)
    {
        float dpi = DeviceDpi / 96f;
        var bg = Color.FromArgb(Theme.IsDark ? design.Dark.Window : design.Light.Window);
        using (var path = RoundedPath(r, 4 * dpi))
        using (var brush = new SolidBrush(bg))
            g.FillPath(brush, path);
        var theme = BadgeTheme.Of(design);
        // 질감(광택·파스텔)이 보이도록 칸에 들어가는 가장 큰 배율(실제 배지 100% 까지)로 그린다.
        float gap = 2 * dpi, scale;
        using (var ko1 = BadgeRenderer.Render(ImeState.Hangul, BadgeStyle.Pill, dpi, theme))
        using (var en1 = BadgeRenderer.Render(ImeState.English, BadgeStyle.Pill, dpi, theme))
            scale = dpi * Math.Min(1f, Math.Min((r.Width - gap) / (ko1.Width + en1.Width), r.Height / Math.Max(ko1.Height, en1.Height)));
        using var ko = BadgeRenderer.Render(ImeState.Hangul, BadgeStyle.Pill, scale, theme);
        using var en = BadgeRenderer.Render(ImeState.English, BadgeStyle.Pill, scale, theme);
        float total = ko.Width + gap + en.Width;
        float x = r.Left + (r.Width - total) / 2, y = r.Top + (r.Height - ko.Height) / 2;
        g.DrawImage(ko, new RectangleF(x, y, ko.Width, ko.Height), new Rectangle(Point.Empty, ko.Size), GraphicsUnit.Pixel);
        g.DrawImage(en, new RectangleF(x + ko.Width + gap, y, en.Width, en.Height), new Rectangle(Point.Empty, en.Size), GraphicsUnit.Pixel);
    }

    /// <summary>캐릭터 타일: 짧은 caret 오른쪽에 그 캐릭터의 한글 배지. 귀가 있어 둥근 배지보다 조금 작게 그린다.</summary>
    void DrawCharacterTile(Graphics g, RectangleF r, Theme.Palette p, string character)
    {
        float dpi = DeviceDpi / 96f;
        using var bmp = BadgeRenderer.Render(ImeState.Hangul, BadgeStyle.Pill, 0.78f * dpi, BadgeTheme.From(_draft).Unstretched with { Character = character }, 100);
        var caret = new Rectangle((int)(r.Left + 6 * dpi), (int)(r.Top + r.Height / 2 - 8 * dpi), 1, (int)(16 * dpi));
        using (var pen = new Pen(p.Text, Math.Max(1f, dpi))) g.DrawLine(pen, caret.Left, caret.Top, caret.Left, caret.Bottom);
        var pos = new Point(caret.Right + (int)(3 * dpi), (int)(r.Top + r.Height / 2 - bmp.Height / 2f));
        g.DrawImage(bmp, new Rectangle(pos, bmp.Size), new Rectangle(Point.Empty, bmp.Size), GraphicsUnit.Pixel);
    }

    /// <summary>모양 타일: 짧은 caret 오른쪽에 그 모양의 한글 배지를 실제 렌더러로 그린다.</summary>
    void DrawStyleTile(Graphics g, RectangleF r, Theme.Palette p, BadgeStyle style)
    {
        float dpi = DeviceDpi / 96f;
        var theme = BadgeTheme.From(_draft).Unstretched with { Character = BadgeCharacters.None };
        var draw = style == BadgeStyle.DotFlash ? BadgeStyle.Pill : style;
        float scale = 0.85f * dpi;
        using var bmp = BadgeRenderer.Render(ImeState.Hangul, draw, scale, theme, 100);
        var caret = new Rectangle((int)(r.Left + 6 * dpi), (int)(r.Top + r.Height / 2 - 8 * dpi), 1, (int)(16 * dpi));
        using (var pen = new Pen(p.Text, Math.Max(1f, dpi))) g.DrawLine(pen, caret.Left, caret.Top, caret.Left, caret.Bottom);
        // 밑줄은 caret 아래, 나머지는 caret 오른쪽에 세로 가운데. 점은 둘레의 특수 키 표시 자리(Side·Tail)를 빼고 몸통으로 맞춘다.
        float body = bmp.Height - BadgeLayout.Tail(draw, scale);
        var pos = style == BadgeStyle.Underline
            ? new Point(caret.Left - bmp.Width / 2 + 1, caret.Bottom + (int)(2 * dpi))
            : new Point(caret.Right + (int)(4 * dpi) - BadgeLayout.Side(draw, scale), (int)(r.Top + r.Height / 2 - body / 2f));
        g.DrawImage(bmp, new Rectangle(pos, bmp.Size), new Rectangle(Point.Empty, bmp.Size), GraphicsUnit.Pixel);
    }

    /// <summary>
    /// 위치 타일: 가운데 caret 을 두고 그 위치에 점 배지를 놓는다. 어디에 뜨는지 한눈에 보인다.
    /// 타일 그림 칸은 낮아서 타일 안에서 자리를 정하면 "위에 자리가 없으면 아래로" 가 끼어들어 위·아래 타일이 똑같아진다.
    /// 그래서 넓은 영역에서 자리를 정한 뒤 caret 과 배지를 묶어 타일 세로 가운데로 옮긴다.
    /// </summary>
    void DrawPlacementTile(Graphics g, RectangleF r, Theme.Palette p, BadgePlacement placement)
    {
        float dpi = DeviceDpi / 96f;
        using var bmp = BadgeRenderer.Render(ImeState.Hangul, BadgeStyle.Dot, dpi, BadgeTheme.From(_draft).Unstretched with { Character = BadgeCharacters.None }, 100);
        var caret = new Rectangle((int)(r.Left + r.Width / 2), 0, 1, (int)(12 * dpi));
        var room = Rectangle.Inflate(caret, 1000, 1000);
        var pos = BadgeLayout.Compute(new LayoutInput(caret, bmp.Size, BadgeStyle.Dot, placement, dpi, room));
        int top = Math.Min(caret.Top, pos.Y), bottom = Math.Max(caret.Bottom, pos.Y + bmp.Height);
        int dy = (int)Math.Round(r.Top + (r.Height - (bottom - top)) / 2f) - top;
        caret.Offset(0, dy);
        pos.Offset(0, dy);
        using (var pen = new Pen(p.Text, Math.Max(1f, dpi))) g.DrawLine(pen, caret.Left, caret.Top, caret.Left, caret.Bottom);
        g.DrawImage(bmp, new Rectangle(pos, bmp.Size), new Rectangle(Point.Empty, bmp.Size), GraphicsUnit.Pixel);
    }

    /// <summary>
    /// 표시 방식 타일(UX-07): 위에 짧은 글·caret·배지 그림, 아래에 한 줄 설명. 늘 보이기 = 또렷한 배지, 타이핑 중 옅게 = 옅은 배지와 치는 중인 글,
    /// 바뀔 때만 = 배지와 초시계. 배지는 지금 테마·색의 한글 배지(실제 렌더러).
    /// </summary>
    void DrawVisibilityTile(Graphics g, RectangleF r, Theme.Palette p, string value)
    {
        float dpi = DeviceDpi / 96f;
        float artH = 30 * dpi;
        int opacity = value == BadgeVisibility.DimWhileTyping ? 35 : 100;
        using var bmp = BadgeRenderer.Render(ImeState.Hangul, BadgeStyle.Pill, 0.8f * dpi, BadgeTheme.From(_draft).Unstretched with { Character = BadgeCharacters.None }, opacity);
        using var sample = new Font(BadgeRenderer.FontFamily, 9f);
        const TextFormatFlags flat = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;
        string typed = value == BadgeVisibility.DimWhileTyping ? "가나다라" : "가나";
        var ts = TextRenderer.MeasureText(g, typed, sample, Size.Empty, flat);
        float x = r.Left + 4 * dpi, mid = r.Top + artH / 2;
        TextRenderer.DrawText(g, typed, sample, new Rectangle((int)x, (int)(mid - ts.Height / 2f), ts.Width, ts.Height), p.Text, flat);
        float cx = x + ts.Width + 1 * dpi;
        using (var pen = new Pen(p.Text, Math.Max(1f, dpi))) g.DrawLine(pen, cx, mid - 7 * dpi, cx, mid + 7 * dpi);
        var at = new Rectangle((int)(cx + 3 * dpi), (int)(mid - bmp.Height / 2f), bmp.Width, bmp.Height);
        g.DrawImage(bmp, at, new Rectangle(Point.Empty, bmp.Size), GraphicsUnit.Pixel);
        if (value == BadgeVisibility.OnChange)
        {
            using var icon = Theme.IconFont((int)Math.Round(14 * dpi));
            if (icon is not null)
                TextRenderer.DrawText(g, Glyphs.ShiftNow, icon, new Rectangle(at.Right + (int)(4 * dpi), (int)(mid - 8 * dpi), (int)(16 * dpi), (int)(16 * dpi)), p.SubtleText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
        // 한 줄(좁으면 두 줄) 설명
        using var small = new Font(Font.FontFamily, Font.Size * 0.84f);
        var textRect = new Rectangle((int)(r.Left + 2 * dpi), (int)(r.Top + artH + 2 * dpi), (int)(r.Width - 4 * dpi), (int)(r.Height - artH - 2 * dpi));
        TextRenderer.DrawText(g, Strings.Get("visibility." + value + ".desc"), small, textRect, p.SubtleText,
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }

    // ── 도우미 ──
    /// <summary>
    /// 카드 하나: 아이콘, 제목(key, 니모닉 포함), 설명(key + ".desc", 한 줄), 오른쪽 컨트롤 또는 아래 넓은 내용.
    /// key + ".details" 가 있으면 "자세히" 로 펼치는 긴 설명(UX-06). 설명이 없는 키(".desc" 없음)는 설명 줄 없이.
    /// </summary>
    SettingsCard Card(string glyph, string key, Control? action = null, Control? body = null)
    {
        var card = new SettingsCard { Glyph = glyph, Title = Strings.Get(key), Description = Strings.TryGet(key + ".desc", out var desc) ? desc : "" };
        if (action is not null) card.Action = action;
        if (body is not null) card.Body = body;
        if (Strings.TryGet(key + ".details", out var details)) card.Details = details;
        return card;
    }

    /// <summary>다른 카드 안의 하위 행(특수 키 카드의 Caps Lock 등): 아이콘 없이 제목·한 줄 설명·오른쪽 토글.</summary>
    static SettingsCard SubCard(string key, Control action) => new()
    {
        Flat = true, Title = Strings.Get(key), Description = Strings.Get(key + ".desc"), Action = action,
    };

    /// <summary>특수 키 카드의 요약 줄: 지금 켜진 표시와 그 기호. 기호가 무슨 뜻인지 알려 주는 범례도 된다.</summary>
    string KeysSummary()
    {
        var on = new List<string>();
        if (_draft.ShowCapsLock) on.Add(Strings.Get("keys.caps"));
        if (_draft.ShowCapsLock && _draft.ShowShiftHold) on.Add(Strings.Get("keys.shift"));
        if (_draft.ShowInsert) on.Add(Strings.Get("keys.insert"));
        return on.Count == 0 ? Strings.Get("look.keys.none") : Strings.Format("look.keys.on", string.Join("  ·  ", on));
    }

    /// <summary>누를 수 있는 카드(폴더·웹 페이지 열기). 오른쪽 끝에 "새 창에서 열기" 표시.</summary>
    SettingsCard Link(string glyph, string key, Action onClick, string trailing = Glyphs.OpenExternal)
    {
        var card = Card(glyph, key);
        card.Clickable = true;
        card.TrailingGlyph = trailing;
        card.Click += (_, _) => onClick();
        return card;
    }

    SectionHeader Section(string key) => new(Strings.Get(key), _sectionFont);

    NoteLabel Note(string text) => new(text, _hintFont);

    /// <summary>"켬/끔" 이 붙은 토글(카드 오른쪽). 이름은 카드 제목이 준다.</summary>
    ToggleSwitch Toggle(Action<bool> onChange)
    {
        var t = new ToggleSwitch { AutoSize = true, OnText = Strings.Get("toggle.on"), OffText = Strings.Get("toggle.off"), Margin = Padding.Empty };
        t.CheckedChanged += (_, _) => onChange(t.Checked);
        return t;
    }

    static AccentButton Button(string key, Action onClick)
    {
        var b = new AccentButton { Text = Strings.Get(key), AutoSize = true };
        b.Click += (_, _) => onClick();
        return b;
    }

    /// <summary>고르기 상자(카드 오른쪽). 휠은 받지 않아 페이지 스크롤 중에 값이 바뀌지 않는다(<see cref="ThemedComboBox"/>).</summary>
    static ThemedComboBox Combo(int width, IEnumerable<string> items, Action<int> onChange)
    {
        var c = new ThemedComboBox { Width = width };
        c.SetItems(items);
        c.SelectedIndexChanged += (_, _) => onChange(Math.Max(0, c.SelectedIndex));
        return c;
    }

    /// <summary>가로로 나란히(카드 오른쪽의 여러 컨트롤).</summary>
    static FlowLayoutPanel Row(params Control[] controls)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = Padding.Empty };
        panel.Controls.AddRange(controls);
        return panel;
    }

    /// <summary>카드 몸통 안의 작은 캡션(보조 글자색). 배지 모양 카드의 "기본" / "캐릭터" 줄 이름.</summary>
    Label Caption(string key) => new()
    {
        Text = Strings.Get(key), AutoSize = true, Font = _hintFont, ForeColor = SystemColors.GrayText, UseMnemonic = false, Margin = Padding.Empty,
    };

    /// <summary>슬라이더 + 현재 값(왼쪽). 값은 <paramref name="step"/> 단위로 맞춰진다(예: 137% → 135%).</summary>
    static Control Slider(out AccentSlider bar, int min, int max, int step, int page, string unit, Action<int> onChange)
    {
        var s = new AccentSlider { Minimum = min, Maximum = max, SmallChange = step, LargeChange = page, Width = 220, Margin = Padding.Empty };
        var value = new Label { AutoSize = true, Margin = new Padding(0, 6, 8, 0), MinimumSize = new Size(56, 0), TextAlign = ContentAlignment.TopRight, Text = $"{s.Value}{unit}" };
        s.ValueChanged += (_, _) => { value.Text = $"{s.Value}{unit}"; onChange(s.Value); };
        bar = s;
        return Row(value, s);
    }

    /// <summary>가로·세로 길이 슬라이더(<see cref="BadgeStretch"/>). 권장값(100%)이면 값 옆에 "권장" 을 붙인다.</summary>
    static Control StretchSlider(out AccentSlider bar, Action<int> onChange)
    {
        var row = Slider(out bar, BadgeStretch.Min, BadgeStretch.Max, 5, 25, "%", onChange);
        var s = bar;
        var value = (Label)row.Controls[0];
        void Label() => value.Text = s.Value == BadgeStretch.Recommended ? Strings.Format("look.stretch.recommended", s.Value) : $"{s.Value}%";
        s.ValueChanged += (_, _) => Label();
        Label();
        return row;
    }

    /// <summary>색 견본 팔레트 + 현재 색의 16진수 표시.</summary>
    Control Swatches(out ColorSwatches swatches, out Label hex, Action<string> onChange)
    {
        var s = new ColorSwatches { Margin = new Padding(0, 0, 8, 0) };
        var h = new Label { AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(0, 7, 0, 0), Font = _hintFont };
        s.ColorChanged += (_, _) => { h.Text = s.Hex; onChange(s.Hex); Touch(); };
        swatches = s; hex = h;
        return Row(s, h);
    }

    void UpdateHint()
    {
        _commands.Hint = Strings.Get(_dirty ? "settings.hint.dirty" : "settings.hint.clean");
        _revert.Enabled = _dirty;
    }

    /// <summary>자동 시작 토글. 컨트롤을 채우는 중(값을 싣는 중)이면 기억만 하고, 사용자가 바꿨으면 바로 레지스트리에 반영한다.</summary>
    void SetAutostart(bool on)
    {
        if (_loading || on == _autostart) { _autostart = on; return; }
        if (!Autostart.Set(on))
        {
            Dialogs.Warning(Strings.Get("autostart.failed"), Strings.Get("autostart.failed.text"));
            BeginInvoke(() => { if (IsDisposed) return; _loading = true; try { _autostartBox.Checked = _autostart; } finally { _loading = false; } });
            return;
        }
        _autostart = on;
        _dirty = true;
        UpdateHint();
    }

    /// <summary>[되돌리기]: 창을 열었을 때의 설정(자동 시작 포함)으로 돌아가고 저장한다. 언어도 돌아가면 새 창으로 갈아 끼운다(<see cref="Touch"/>).</summary>
    void Revert()
    {
        _draft.CopyFrom(_original);
        if (_autostart != _originalAutostart || Autostart.ReadCommand() != _originalAutostartCommand)
        {
            if (Autostart.Restore(_originalAutostartCommand)) _autostart = _originalAutostart;
            else Dialogs.Warning(Strings.Get("autostart.failed"), Strings.Get("autostart.failed.text"));
        }
        LoadDraftIntoControls();   // Touch 가 저장을 예약한다
        _dirty = false;
        UpdateHint();
        _nav.Focus();   // 눌린 [되돌리기]가 꺼지므로 포커스를 탐색 목록으로
    }

    /// <summary>
    /// 편집 값을 실제 설정에 넣는다. 업데이트 확인 기록(마지막 확인 시각·건너뛴 버전)은 이 창이 편집하는 값이 아니므로 실제 설정의 것을 지킨다:
    /// 창이 열린 동안 [새 버전 확인]이나 하루 한 번 자동 확인이 그 값을 바꿨을 수 있다.
    /// "시작하기" 안내를 보일지도 이 PC 의 상태라 실제 설정의 것을 지킨다([되돌리기]로 닫은 안내가 다시 나타나지 않게).
    /// </summary>
    void Store(Settings from)
    {
        var lastCheck = _live.LastUpdateCheckUtc;
        var skipped = _live.SkippedUpdateTag;
        var onboarding = _live.ShowOnboarding;
        _live.CopyFrom(from);
        _live.LastUpdateCheckUtc = lastCheck;
        _live.SkippedUpdateTag = skipped;
        _live.ShowOnboarding = onboarding;
    }

    /// <summary>초안을 컨트롤에 싣는다. 컨트롤마다 변경 이벤트가 오지만 끝에 한 번만 반영한다.</summary>
    void LoadDraftIntoControls()
    {
        _loading = true;
        try { FillControls(); }
        finally { _loading = false; }
        Touch();
    }

    void FillControls()
    {
        var design = DesignThemes.Get(_draft.Theme);
        _theme.SelectedValue = design.Id;
        _hangulColor.Presets = design.Swatches;
        _englishColor.Presets = design.Swatches;
        bool character = _draft.Character.Length > 0;
        _style.SelectedValue = character ? null : _draft.Style;
        _character.SelectedValue = character ? _draft.Character : null;
        _placement.SelectedValue = _draft.Placement;
        SyncPlacementEnabled();
        _size.Value = _draft.SizePercent;
        _badgeWidth.Value = _draft.BadgeWidthPercent;
        _badgeHeight.Value = _draft.BadgeHeightPercent;
        _opacity.Value = _draft.OpacityPercent;
        FillPoll();
        _hangulColor.Hex = _draft.HangulColor; _hangulHex.Text = _hangulColor.Hex;
        _englishColor.Hex = _draft.EnglishColor; _englishHex.Text = _englishColor.Hex;
        _animate.Checked = _draft.Animate;
        _visibility.SelectedValue = _draft.Visibility;
        _capsLock.Checked = _draft.ShowCapsLock;
        _shiftHold.Checked = _draft.ShowShiftHold;
        _shiftNow.Checked = _draft.ShowShiftImmediately;
        SyncShiftEnabled();
        _insert.Checked = _draft.ShowInsert;
        _autostartBox.Checked = _autostart;
        _fullscreen.Checked = _draft.HideOnFullscreen;
        _trayStateBox.Checked = _draft.TrayShowsState;
        _hotkey.Checked = _draft.HotkeyEnabled;
        _hotkeyBox.Enabled = _draft.HotkeyEnabled;
        _hotkeyBox.Text = _draft.Hotkey;
        _updates.Checked = _draft.CheckForUpdates;
        _language.SelectedIndex = Math.Max(0, Array.FindIndex(Labels.Languages, l => l.value == _draft.Language));
        _sonar.Checked = _draft.CaretSonar;
        _sonarHotkeyBox.Text = _draft.CaretSonarHotkey;
        _sonarSwitch.Checked = _draft.CaretSonarOnSwitch;
        _focusSteal.Checked = _draft.FocusStealWarning;
        FillCalloutSize();
        _selection.Checked = _draft.ShowSelection;
        _password.Checked = _draft.PasswordWarning;
        _keepMode.Checked = _draft.KeepImeMode;
        _herdrCaret.Checked = _draft.HerdrScreenCaret;
        SyncExperimentalEnabled();
        ReloadExcluded();
        _trackMissed.Checked = _draft.TrackMissedApps;
        ReloadMissed(force: true);
    }

    /// <summary>테마를 고르면 배지 색도 그 테마의 기본색으로, 견본도 그 테마의 것으로 바꾼다. 창은 <see cref="Touch"/> 에서 다시 칠한다.</summary>
    void ChooseTheme(DesignTheme design)
    {
        _draft.Theme = design.Id;
        _draft.HangulColor = design.HangulColor;
        _draft.EnglishColor = design.EnglishColor;
        LoadDraftIntoControls();
    }

    /// <summary>편집 내용을 실제 설정에 복사하고 알린다. 창 밖 배지가 바로 바뀐다.</summary>
    void Touch()
    {
        if (_loading) return;   // 컨트롤을 채우는 중에는 마지막에 한 번만
        _draft.Normalize();
        Store(_draft);
        _dirty = true;
        UpdateHint();
        _saveTimer.Stop();   // 마지막 변경 뒤 SaveDelayMs 에 한 번 저장
        _saveTimer.Start();
        Changed?.Invoke();   // BadgeForm 이 여기서 Strings.Setting 을 새 언어로 맞춘다
        var design = DesignThemes.Get(_draft.Theme);
        if (!ReferenceEquals(design, _painted)) { _painted = Theme.Design = design; Recolor(); }
        _style?.Invalidate();       // 타일은 배지 색을 쓴다
        _character?.Invalidate();
        _placement?.Invalidate();
        _visibility?.Invalidate();
        if (_keysCard is not null) _keysCard.Description = KeysSummary();
        if (_startCard is { Visible: true }) _startCard.Description = StartText();   // 단축키가 바뀌었을 수 있다
        RefreshPreview();
        if (Strings.IsKorean != _builtKorean) LanguageChanged?.Invoke();
    }

    /// <summary>미리보기를 다시 그린다. DotFlash 면 실제 배지처럼 글자 배지로 시작해 1.5초 뒤 점으로 바뀐다.</summary>
    void RefreshPreview()
    {
        _flashTimer.Stop();
        _flashing = _draft.Style == BadgeStyle.DotFlash;
        if (_flashing) _flashTimer.Start();
        _preview?.Invalidate();
    }

    // ── 미리보기 ──
    // 작은 편집기처럼 여러 줄의 글을 놓고, 그중 두 줄(한글·영문) 끝에 caret 과 배지를 그린다.
    // 옆줄 글자가 있어야 배지가 무엇을 얼마나 가리는지(위치)와 얼마나 비치는지(불투명도)가 눈에 보인다.
    // 페이지 제목 아래에 고정하므로 칸을 낮게 두고, 편집기의 일부만 보여 준다(PreviewOffset 이 caret 줄과 배지가 보이게 글을 옮긴다).
    // 아래 값은 96 DPI 기준 픽셀이고 그릴 때 배율을 곱한다.
    const int PreviewHeight = 140;
    const int PreviewRowPitch = 28;      // 줄 간격. 100% 배지(약 26px)가 caret 줄과 옆줄 사이에 놓이며 옆줄 글자를 덮는다
    const int PreviewLeftMargin = 18;
    const int PreviewEdge = 4;           // 배지가 칸 위아래 끝에 붙지 않게 남기는 여백
    /// <summary>미리보기를 고정한 뒤에도 아래 카드가 이만큼은 보여야 고정한다. 이보다 낮은 창에서는 미리보기도 함께 스크롤한다.</summary>
    const int MinCardRoom = 240;
    /// <summary>미리보기를 고정한 동안 아래 페이지 맨 위에 더 비우는 여백(경계선과 첫 소제목 사이).</summary>
    const int PinnedTopGap = 8;

    /// <summary>
    /// 미리보기 줄. 상태가 있는 줄은 글자 끝에 caret 과 그 상태의 배지를 그리고, 나머지는 옅은 색 채움 글이다.
    /// 두 caret 줄 사이와 위아래에 채움 줄을 두어 "위"·"아래" 어느 위치든 배지가 덮는 옆줄 글자가 있다.
    /// 칸보다 줄이 많아 위아래 줄은 잘려 보인다.
    /// </summary>
    static readonly (string text, ImeState? state)[] PreviewRows =
    {
        ("the quick brown fox", null),
        ("over the lazy dog", null),
        ("안녕하세요", ImeState.Hangul),
        ("다람쥐 헌 쳇바퀴에", null),
        ("hello world", ImeState.English),
        ("가나다라 마바사아", null),
        ("abcd efgh ijkl mnop", null),
    };

    // 미리보기 배경. 왼쪽은 흰 종이(메모장), 오른쪽은 어두운 편집기(VS Code 기본 테마)와 비슷한 색.
    static readonly Color LightBg = Color.White, LightText = Color.FromArgb(0x1B, 0x1B, 0x1B), LightCaption = Color.FromArgb(0x8A, 0x8A, 0x8A);
    static readonly Color DarkBg = Color.FromArgb(0x1E, 0x1E, 0x1E), DarkText = Color.FromArgb(0xD4, 0xD4, 0xD4), DarkCaption = Color.FromArgb(0x7A, 0x7A, 0x7A);

    /// <summary>미리보기의 선택 영역 바탕: 밝은 쪽은 Windows 기본 입력칸(파랑 + 흰 글자), 어두운 쪽은 VS Code 어두운 테마.</summary>
    static readonly Color LightSelection = Color.FromArgb(0x00, 0x78, 0xD7), DarkSelection = Color.FromArgb(0x26, 0x4F, 0x78);

    /// <summary>미리보기에 그릴 모양. DotFlash 는 바뀐 직후엔 글자 배지, 1.5초 뒤엔 점(<see cref="_flashing"/>).</summary>
    BadgeStyle PreviewStyle => _draft.Style == BadgeStyle.DotFlash ? (_flashing ? BadgeStyle.Pill : BadgeStyle.Dot) : _draft.Style;

    /// <summary>미리보기 카드를 접거나 편다. 접으면 그림을 빼고 제목 줄과 [펼치기]만 남는다.</summary>
    void ApplyPreviewCollapsed()
    {
        bool collapsed = _previewCollapsed;
        // 글자를 먼저 바꾼다: 몸통을 바꿀 때 카드가 단추 크기를 다시 재어 자리를 잡는다.
        _previewToggle.Text = Strings.Get(collapsed ? "preview.expand" : "preview.collapse");
        _previewToggle.AccessibleName = Strings.Get(collapsed ? "preview.expand.name" : "preview.collapse.name");
        _previewCard.Body = collapsed ? null : _preview;
    }

    /// <summary>
    /// 미리보기를 모양 페이지 제목 아래에 고정할지, 카드들 맨 위에 두고 함께 스크롤할지 정한다. 창 크기가 바뀌거나 접고 펼 때 부른다.
    /// 고정하면 아래 카드가 보이는 높이가 그만큼 줄어든다. 남는 높이가 <see cref="MinCardRoom"/> 보다 작으면(낮은 창) 고정하지 않는다.
    /// 접은 미리보기는 낮아서 거의 늘 고정된다.
    /// </summary>
    void PlacePreview()
    {
        if (_previewCard is null || _content is null) return;
        int room = _content.ClientSize.Height - _header.Height - _commands.Height;
        bool pin = room - _previewHost.HeightFor(_previewCard, _content.ClientSize.Width) >= LogicalToDeviceUnits(MinCardRoom);
        var stack = _pages[(int)SettingsPage.Appearance];
        Control target = pin ? _previewHost : stack;
        if (_previewCard.Parent != target)
        {
            bool focused = _previewCard.ContainsFocus;
            _previewCard.Parent?.Controls.Remove(_previewCard);
            target.Controls.Add(_previewCard);
            target.Controls.SetChildIndex(_previewCard, 0);   // 함께 스크롤할 때는 카드들 맨 위
            if (focused) _previewToggle.Focus();
        }
        stack.ExtraTop = pin ? PinnedTopGap : 0;   // 고정한 미리보기의 경계선 바로 밑에 첫 항목이 붙지 않게
        _previewHost.Visible = pin && CurrentPage == SettingsPage.Appearance;
    }

    /// <summary>
    /// 왼쪽 절반은 밝은 배경, 오른쪽 절반은 어두운 배경이라 어느 편집기에서 써도 어떻게 보일지 한 번에 확인할 수 있다.
    /// 배지는 실제 렌더러·위치 계산을 그대로 써서 창 밖 배지와 똑같이 보인다. 전체는 둥근 모서리 안에 그린다.
    /// </summary>
    void PaintPreview(Graphics g)
    {
        float dpi = DeviceDpi / 96f;
        var client = _preview.ClientRectangle;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(_preview.Parent?.BackColor ?? Theme.Current.Card);

        using var font = new Font(BadgeRenderer.FontFamily, 11f);
        // 기본 StringFormat 은 글자 양옆에 여백을 더해 caret 이 마지막 글자에서 떨어져 보인다(배지가 왼쪽인지 오른쪽인지 헷갈림).
        using var fmt = new StringFormat(StringFormat.GenericTypographic);
        int lineH = (int)Math.Ceiling(font.GetHeight(g));
        float left = PreviewLeftMargin * dpi, pitch = PreviewRowPitch * dpi;

        // 1) 줄과 caret 자리. 반쪽의 왼쪽 위, 첫 줄 위를 y=0 으로 잰다(두 반쪽이 같은 자리를 쓴다).
        //    두 줄 모두 평소 모습(한 / a)이다. 예전에는 Caps Lock 표시가 켜져 있으면 영문 줄을 "HELLO WORLD" + A 로 그려,
        //    늘 보게 될 a 배지가 미리보기에 없었다. Caps Lock 모습은 구석의 작은 범례로 따로 보여 준다(3).
        var lines = new string[PreviewRows.Length];
        var widths = new float[PreviewRows.Length];
        var carets = new List<(ImeState state, Rectangle caret)>();
        // 실험 기능 "선택 영역 덮어쓰기 표시"를 켰으면 한글 줄을 선택한 모습으로(선택 바탕 + 점선 배지) 보여 준다(VW-13).
        int selectedRow = _draft.ShowSelection ? Array.FindIndex(PreviewRows, p => p.state == ImeState.Hangul) : -1;
        for (int r = 0; r < PreviewRows.Length; r++)
        {
            var (text, state) = PreviewRows[r];
            lines[r] = text;
            widths[r] = g.MeasureString(lines[r], font, PointF.Empty, fmt).Width;
            if (state is null) continue;
            carets.Add((state.Value, new Rectangle((int)Math.Round(left + widths[r] + dpi), (int)Math.Round(r * pitch), 1, lineH)));
        }

        // 2) 배지. 미리보기에서는 화면 가장자리 대피(위에 자리가 없으면 아래로, 왼쪽에 없으면 오른쪽으로)를 하지 않는다.
        //    고른 위치를 그대로 지켜야 위/아래·왼쪽/오른쪽 차이가 보인다.
        float scale = dpi * _draft.SizePercent / 100f;
        var theme = BadgeTheme.From(_draft);
        var style = PreviewStyle;
        var room = new Rectangle(-4096, -4096, 8192, 8192);
        var badges = new List<(Bitmap bmp, Rectangle bounds)>();
        // 3) Caps Lock 범례: Caps Lock 표시가 켜져 있으면 반쪽마다 비어 있는 구석에 "Caps Lock 켜짐 [A]" 를 작게 둔다.
        //    줄을 하나 더 두면 칸이 높아져야 해서(200% 배지가 잘림) 줄 대신 범례로 보여 준다. 자리가 없으면(좁은 창·큰 배지) 생략한다.
        Bitmap? capsBmp = _draft.ShowCapsLock ? BadgeRenderer.Render(ImeState.English, style, scale, theme, _draft.OpacityPercent, capsLock: true) : null;
        try
        {
            foreach (var (state, caret) in carets)
            {
                bool selected = selectedRow >= 0 && state == PreviewRows[selectedRow].state;
                var bmp = BadgeRenderer.Render(state, style, scale, theme, _draft.OpacityPercent, selection: selected);
                var pos = BadgeLayout.Compute(new LayoutInput(caret, bmp.Size, style, _draft.Placement, scale, room, WidthScale: theme.WidthScale));
                badges.Add((bmp, new Rectangle(pos, bmp.Size)));
            }
            int dy = PreviewOffset(carets.Select(c => c.caret).ToList(), badges.Select(b => b.bounds).ToList(), client.Height, (int)Math.Round(PreviewEdge * dpi));

            using var clip = RoundedPath(new RectangleF(0.5f, 0.5f, client.Width - 1, client.Height - 1), 6 * dpi);
            var saved = g.Save();
            g.SetClip(clip);
            int half = client.Width / 2;
            PaintHalf(new Rectangle(client.Left, client.Top, half, client.Height), LightBg, LightText, LightCaption, LightSelection, Color.White, Strings.Get("preview.light"));
            PaintHalf(new Rectangle(client.Left + half, client.Top, client.Width - half, client.Height), DarkBg, DarkText, DarkCaption, DarkSelection, DarkText, Strings.Get("preview.dark"));
            g.Restore(saved);
            using var border = new Pen(Theme.Current.Border);
            g.DrawPath(border, clip);

            void PaintHalf(Rectangle area, Color bg, Color fg, Color caption, Color selectionBg, Color selectionFg, string title)
            {
                var state = g.Save();
                g.SetClip(area, CombineMode.Intersect);   // 큰 배지가 반대쪽 배경으로 넘어가지 않게
                using (var bgBrush = new SolidBrush(bg)) g.FillRectangle(bgBrush, area);

                // 글과 caret 을 먼저 모두 그린다. 배지는 그 위에 얹혀야 하므로(실제로도 배지는 최상위 창이다) 나중에 그린다.
                using var textBrush = new SolidBrush(fg);
                using var fillerBrush = new SolidBrush(Mix(fg, bg, 0.55f));
                using var selectionBrush = new SolidBrush(selectionBg);
                using var selectedTextBrush = new SolidBrush(selectionFg);
                using var caretPen = new Pen(fg, Math.Max(1f, (float)Math.Round(dpi)));
                int top = area.Top + dy;
                var taken = new List<Rectangle>();   // 글·배지가 차지한 곳. 캡션은 여기와 겹치지 않게 놓는다
                // 칸 위아래 끝에 반도 안 걸치는 줄은 그리지 않는다. 몇 px 만 보이면 글자가 아니라 얼룩처럼 보인다.
                bool Shown(float y) => Math.Min(y + lineH, area.Bottom) - Math.Max(y, area.Top) >= lineH / 2f;
                for (int r = 0; r < lines.Length; r++)
                {
                    float y = top + r * pitch;
                    if (!Shown(y)) continue;
                    if (r == selectedRow)
                        g.FillRectangle(selectionBrush, area.Left + left, y, widths[r] + dpi, lineH);
                    g.DrawString(lines[r], font, r == selectedRow ? selectedTextBrush : PreviewRows[r].state is null ? fillerBrush : textBrush, area.Left + left, y, fmt);
                    taken.Add(new Rectangle((int)(area.Left + left), (int)y, (int)Math.Ceiling(widths[r] + 3 * dpi), lineH));
                }
                foreach (var (_, caret) in carets)
                    if (Shown(top + caret.Top))
                        g.DrawLine(caretPen, area.Left + caret.Left, top + caret.Top, area.Left + caret.Left, top + caret.Bottom);
                // 픽셀 크기를 명시한다. Point 만 주는 오버로드는 비트맵의 DPI(96)와 화면 DPI 차이만큼 확대해 버린다.
                foreach (var (bmp, b) in badges)
                {
                    var at = new Rectangle(area.Left + b.X, top + b.Y, b.Width, b.Height);
                    g.DrawImage(bmp, at, new Rectangle(Point.Empty, bmp.Size), GraphicsUnit.Pixel);
                    taken.Add(at);
                }

                // 캡션("밝은 배경")은 글·배지를 가리지 않는 구석에: 오른쪽 위, 막히면 오른쪽 아래. 둘 다 막히면(좁은 창에 큰 배지) 생략한다.
                using var capFont = Theme.HintFont(Font);
                const TextFormatFlags capFlags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
                var cap = TextRenderer.MeasureText(g, title, capFont, Size.Empty, capFlags);
                int capX = area.Right - (int)(10 * dpi) - cap.Width, margin = (int)(5 * dpi);
                foreach (var spot in new[] { new Rectangle(capX, area.Top + margin, cap.Width, cap.Height), new Rectangle(capX, area.Bottom - margin - cap.Height, cap.Width, cap.Height) })
                {
                    var clearance = Rectangle.Inflate(spot, (int)(10 * dpi), (int)(2 * dpi));   // 배지 바로 옆이면 "한 밝은 배경" 처럼 붙어 읽힌다
                    if (taken.Any(clearance.IntersectsWith)) continue;
                    TextRenderer.DrawText(g, title, capFont, spot, caption, capFlags);
                    taken.Add(spot);
                    break;
                }

                // Caps Lock 범례: 오른쪽 아래, 막히면 오른쪽 위(캡션이 아래로 갔을 때). 글자 왼쪽 끝이 본문 글 자리를 넘보면 생략한다.
                if (capsBmp is not null)
                {
                    string legend = Strings.Get("preview.caps");
                    var ls = TextRenderer.MeasureText(g, legend, capFont, Size.Empty, capFlags);
                    int gap = (int)Math.Round(6 * dpi), w = ls.Width + gap + capsBmp.Width, h = Math.Max(ls.Height, capsBmp.Height);
                    int x = area.Right - (int)(10 * dpi) - w;
                    foreach (int y in new[] { area.Bottom - margin - h, area.Top + margin })
                    {
                        var spot = new Rectangle(x, y, w, h);
                        if (spot.Left < area.Left + (int)left || taken.Any(Rectangle.Inflate(spot, (int)(10 * dpi), (int)(2 * dpi)).IntersectsWith)) continue;
                        TextRenderer.DrawText(g, legend, capFont, new Rectangle(x, y + (h - ls.Height) / 2, ls.Width, ls.Height), caption, capFlags);
                        g.DrawImage(capsBmp, new Rectangle(x + ls.Width + gap, y + (h - capsBmp.Height) / 2, capsBmp.Width, capsBmp.Height),
                            new Rectangle(Point.Empty, capsBmp.Size), GraphicsUnit.Pixel);
                        taken.Add(spot);
                        break;
                    }
                }
                g.Restore(state);
            }
        }
        finally
        {
            foreach (var (bmp, _) in badges) bmp.Dispose();
            capsBmp?.Dispose();
        }
    }

    /// <summary>
    /// 미리보기 글의 세로 자리(첫 줄 위의 y). caret 줄들을 칸 가운데에 두고, 배지가 칸 위나 아래로 넘치면 그만큼 글을 밀어 넣는다.
    /// 그래서 크기를 키우거나 위치를 위↔아래로 바꾸면 글이 몇 px 움직인다. caret 줄은 늘 다 보이게 하므로, 배지가 아주 커서
    /// (250% 넘게) 다 들어가지 않으면 배지 바깥쪽이 잘린다.
    /// </summary>
    static int PreviewOffset(List<Rectangle> carets, List<Rectangle> badges, int height, int edge)
    {
        int caretTop = carets.Min(c => c.Top), caretBottom = carets.Max(c => c.Bottom);
        int dy = (height - (caretBottom - caretTop)) / 2 - caretTop;
        int top = Math.Min(caretTop, badges.Min(b => b.Top)) + dy;
        int bottom = Math.Max(caretBottom, badges.Max(b => b.Bottom)) + dy;
        if (top < edge) dy += edge - top;
        else if (bottom > height - edge) dy -= bottom - (height - edge);
        int min = edge - caretTop, max = height - edge - caretBottom;
        return max < min ? min : Math.Clamp(dy, min, max);
    }

    /// <summary><paramref name="a"/> 에서 <paramref name="b"/> 쪽으로 <paramref name="t"/>(0~1)만큼 섞은 색.</summary>
    static Color Mix(Color a, Color b, float t) => Color.FromArgb(
        (int)Math.Round(a.R + (b.R - a.R) * t), (int)Math.Round(a.G + (b.G - a.G) * t), (int)Math.Round(a.B + (b.B - a.B) * t));

    static GraphicsPath RoundedPath(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>닫기·X·Esc·Alt+F4: 되돌리지 않는다. 기다리던 저장이 있으면 지금 한다(새 창으로 갈아 끼울 때도: 저장 내용은 실제 설정 그대로다).</summary>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel || !_saveTimer.Enabled) return;
        _saveTimer.Stop();
        Applied?.Invoke();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _flashTimer.Dispose(); _copiedTimer.Dispose(); _saveTimer.Dispose(); _missedTimer.Dispose(); _tips.Dispose(); _sectionFont.Dispose(); _hintFont.Dispose();
            _appsMenu?.Dispose();
            _preview?.Dispose();   // 접혀 있으면 카드에서 빠져 있어 창과 함께 정리되지 않는다
        }
        base.Dispose(disposing);
    }
}

/// <summary>
/// 미리보기 패널. 슬라이더를 끌 때마다 통째로 다시 그리므로 이중 버퍼가 없으면 배경이 먼저 지워지며 깜빡인다.
/// </summary>
sealed class PreviewPanel : Panel
{
    // 창 크기를 바꾸면 밝은·어두운 반쪽의 경계가 옮겨 가므로 새로 드러난 곳만이 아니라 전체를 다시 그린다.
    public PreviewPanel() { DoubleBuffered = true; SetStyle(ControlStyles.ResizeRedraw, true); }
}

/// <summary>
/// 직접 입력하는 칸(제외 앱 추가). Enter 를 창의 [확인] 대신 이 칸이 받아 "추가" 로 쓴다.
/// </summary>
sealed class InputTextBox : TextBox
{
    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) == Keys.Enter || base.IsInputKey(keyData);
}

/// <summary>
/// 키 조합을 받아 "Ctrl+Alt+H" 로 보여 주는 입력칸. 글자를 타이핑하는 곳이 아니라 눌린 키를 읽는 곳이라
/// 한글 IME 를 끄고(ImeMode.Disable), 잘라내기·붙여넣기 단축키와 Alt 니모닉이 가로채지 못하게 막는다.
/// 보조키(Ctrl/Alt/Shift)만 누른 상태는 무시하고, 유효한 조합(<see cref="HotkeySpec.IsValid"/>)이 완성될 때만 알린다.
/// </summary>
sealed class HotkeyBox : TextBox
{
    public event Action<HotkeySpec>? HotkeyChanged;

    public HotkeyBox()
    {
        ReadOnly = true;
        BackColor = SystemColors.Window;   // ReadOnly 의 회색(비활성처럼 보임) 대신 보통 입력칸 색
        ShortcutsEnabled = false;
        ImeMode = ImeMode.Disable;
        Cursor = Cursors.Hand;
        TextAlign = HorizontalAlignment.Center;
        PlaceholderText = Strings.Get("behavior.hotkey.placeholder");
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        e.Handled = true;
        e.SuppressKeyPress = true;
        var code = e.KeyCode;
        if (code is Keys.ControlKey or Keys.Menu or Keys.ShiftKey or Keys.LWin or Keys.RWin or Keys.None) return;   // 보조키만 눌림
        var mods = HotkeyModifiers.None;
        if (e.Control) mods |= HotkeyModifiers.Control;
        if (e.Alt) mods |= HotkeyModifiers.Alt;
        if (e.Shift) mods |= HotkeyModifiers.Shift;
        var spec = new HotkeySpec(mods, (int)code);
        if (!spec.IsValid) { System.Media.SystemSounds.Beep.Play(); return; }
        Text = spec.ToString();
        HotkeyChanged?.Invoke(spec);
    }

    // Alt+글자가 폼의 니모닉(예: Alt+K)으로 새지 않게, 이 칸에 포커스가 있는 동안은 여기서 끝낸다.
    // (Tab·Enter·Esc 는 KeyDown 전에 ProcessDialogKey 가 처리하므로 포커스 이동과 확인·취소는 그대로 동작한다.)
    protected override bool ProcessDialogChar(char charCode) => Focused || base.ProcessDialogChar(charCode);
}
