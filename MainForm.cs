using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace LiteCross;

public sealed class MainForm : Form
{
    private enum PageId
    {
        Gallery,
        Editor,
        Hotkeys,
        Cursors,
        Settings
    }

    private const int HotkeyToggleId = 0x4101;
    private const int HotkeyNextId = 0x4102;

    public AppSettings Settings { get; private set; }

    public CrosshairProfile? CurrentProfile => Settings.Profiles.Count == 0
        ? null
        : Settings.Profiles[Math.Clamp(Settings.ActiveProfileIndex, 0, Settings.Profiles.Count - 1)];

    private readonly OverlayForm _overlay = new();
    private readonly System.Windows.Forms.Timer _saveTimer = new() { Interval = 450 };
    private bool _savePending;
    private bool _saveErrorShown;
    private string? _startupWarning;

    private SidebarPanel _sidebar = null!;
    private NavButton _navGallery = null!, _navEditor = null!, _navHotkeys = null!, _navCursors = null!, _navSettings = null!;
    private Label _versionLabel = null!;
    private Panel? _root;
    private Panel _topBar = null!, _pageHost = null!;
    private DarkComboBox _profileCombo = null!;
    private RoundedButton _addButton = null!;
    private ToggleSwitch _overlayToggle = null!;
    private Label _overlayLabel = null!;
    private WindowButton _btnMin = null!, _btnMax = null!, _btnClose = null!;

    private GalleryPage _galleryPage = null!;
    private EditorPage _editorPage = null!;
    private HotkeysPage _hotkeysPage = null!;
    private CursorsPage _cursorsPage = null!;
    private SettingsPage _settingsPage = null!;

    private NotifyIcon? _trayIcon;
    private ContextMenuStrip? _trayMenu;
    private ToolStripMenuItem? _trayOpenItem;
    private ToolStripMenuItem? _trayToggleItem;
    private ToolStripMenuItem? _trayExitItem;
    private Icon? _trayAppIcon;
    private bool _trayBalloonShown;

    private bool _updatingUi;
    private bool _exiting;
    private bool _isMaximized;
    private Rectangle _normalBounds;
    private bool _hotkeyToggleRegistered;
    private bool _hotkeyNextRegistered;
    private PageId _currentPage = PageId.Gallery;

    public MainForm()
    {
        var loadResult = SettingsStore.Load();
        Settings = loadResult.Settings;
        Loc.SetLanguage(Settings.Language);
        _startupWarning = loadResult.Warning;
        InitializeWindow();
        BuildUi();
        BuildTray();
        ApplySettingsToUi();
        _overlay.SetProfile(CurrentProfile);
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            FlushSave();
        };
    }

    private void InitializeWindow()
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "LiteCross";
        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
            // Если иконку не удалось загрузить — окно без рамки всё равно работает.
        }

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1180, 760);
        MinimumSize = new Size(1100, 700);
        BackColor = Theme.Bg;
        DoubleBuffered = true;
        Padding = new Padding(1);
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    private static NavButton MakeNav(string text, IconKind icon, int top)
    {
        return new NavButton
        {
            Text = text,
            Icon = icon,
            Location = new Point(12, top),
            Size = new Size(188, 42)
        };
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Bg,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _root = root;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 212));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Левая панель
        _sidebar = new SidebarPanel { Dock = DockStyle.Fill };
        _navGallery = MakeNav(Loc.T("Прицелы", "Crosshairs"), IconKind.Crosshair, 86);
        _navEditor = MakeNav(Loc.T("Редактор", "Editor"), IconKind.Editor, 130);
        _navHotkeys = MakeNav(Loc.T("Горячие клавиши", "Hotkeys"), IconKind.Keyboard, 174);
        _navCursors = MakeNav(Loc.T("Курсоры", "Cursors"), IconKind.Cursor, 218);
        _navCursors.Badge = Settings.CursorsBadgeSeen ? null : Loc.T("Новое", "New");
        _navSettings = new NavButton
        {
            Text = Loc.T("Настройки", "Settings"),
            Icon = IconKind.Settings,
            Location = new Point(12, 0),
            Size = new Size(188, 42)
        };
        _versionLabel = new Label
        {
            Text = $"v{AppInfo.DisplayVersion} · Windows",
            Font = Theme.FontTiny,
            ForeColor = Theme.TextDim,
            BackColor = Theme.SidebarBg,
            AutoSize = true
        };
        _navGallery.Click += (_, _) => ShowPage(PageId.Gallery);
        _navEditor.Click += (_, _) => ShowPage(PageId.Editor);
        _navHotkeys.Click += (_, _) => ShowPage(PageId.Hotkeys);
        _navCursors.Click += (_, _) => ShowPage(PageId.Cursors);
        _navSettings.Click += (_, _) => ShowPage(PageId.Settings);
        _sidebar.Controls.Add(_navGallery);
        _sidebar.Controls.Add(_navEditor);
        _sidebar.Controls.Add(_navHotkeys);
        _sidebar.Controls.Add(_navCursors);
        _sidebar.Controls.Add(_navSettings);
        _sidebar.Controls.Add(_versionLabel);
        _sidebar.Resize += (_, _) => LayoutSidebar();

        // Правая часть
        var right = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = Padding.Empty };
        _pageHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
        _topBar = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Theme.TopBarBg };
        _topBar.Paint += TopBar_Paint;
        _topBar.MouseDown += DragWindow;
        _topBar.DoubleClick += (_, _) => ToggleMaximize();

        _profileCombo = new DarkComboBox
        {
            Location = new Point(22, 13),
            Size = new Size(250, 30),
            Font = Theme.FontMedium
        };
        _profileCombo.SelectedIndexChanged += ProfileCombo_Changed;

        _addButton = new RoundedButton
        {
            Text = "+",
            Font = new Font("Segoe UI Semibold", 12.5f, FontStyle.Regular),
            Location = new Point(282, 10),
            Size = new Size(36, 36),
            CornerRadius = 6,
            FillColor = Theme.Surface,
            HoverColor = Theme.SurfaceHover,
            PressedColor = Theme.SurfaceLight,
            BorderColor = Theme.BorderLight,
            TextColor = Theme.Text
        };
        _addButton.Click += (_, _) => AddNewProfile();

        _overlayToggle = new ToggleSwitch { Size = new Size(52, 28) };
        _overlayToggle.CheckedChanged += OverlayToggle_Changed;

        _overlayLabel = new Label
        {
            AutoSize = true,
            Font = Theme.FontSmall,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.TopBarBg,
            Text = Loc.T("Прицел включён", "Crosshair on")
        };
        _overlayLabel.MouseDown += DragWindow;
        _overlayLabel.DoubleClick += (_, _) => ToggleMaximize();

        _btnMin = new WindowButton { Kind = WindowButtonKind.Minimize };
        _btnMax = new WindowButton { Kind = WindowButtonKind.Maximize };
        _btnClose = new WindowButton { Kind = WindowButtonKind.Close };
        _btnMin.Click += (_, _) => WindowState = FormWindowState.Minimized;
        _btnMax.Click += (_, _) => ToggleMaximize();
        _btnClose.Click += (_, _) => Close();

        _topBar.Controls.Add(_profileCombo);
        _topBar.Controls.Add(_addButton);
        _topBar.Controls.Add(_overlayToggle);
        _topBar.Controls.Add(_overlayLabel);
        _topBar.Controls.Add(_btnMin);
        _topBar.Controls.Add(_btnMax);
        _topBar.Controls.Add(_btnClose);
        _topBar.Resize += (_, _) => LayoutTopBar();

        _galleryPage = new GalleryPage(this) { Dock = DockStyle.Fill };
        _editorPage = new EditorPage(this) { Dock = DockStyle.Fill };
        _hotkeysPage = new HotkeysPage(this) { Dock = DockStyle.Fill };
        _cursorsPage = new CursorsPage(this) { Dock = DockStyle.Fill };
        _settingsPage = new SettingsPage(this) { Dock = DockStyle.Fill };
        _pageHost.Controls.Add(_galleryPage);
        _pageHost.Controls.Add(_editorPage);
        _pageHost.Controls.Add(_hotkeysPage);
        _pageHost.Controls.Add(_cursorsPage);
        _pageHost.Controls.Add(_settingsPage);

        right.Controls.Add(_pageHost);
        right.Controls.Add(_topBar);

        root.Controls.Add(_sidebar, 0, 0);
        root.Controls.Add(right, 1, 0);
        Controls.Add(root);

        LayoutSidebar();
        LayoutTopBar();
        ShowPage(_currentPage);
    }

    private void LayoutSidebar()
    {
        _navSettings.Top = _sidebar.Height - 74;
        _versionLabel.Location = new Point(24, _sidebar.Height - 28);
    }

    private void LayoutTopBar()
    {
        int w = _topBar.ClientSize.Width;
        _btnClose.Location = new Point(w - 46, 0);
        _btnMax.Location = new Point(w - 92, 0);
        _btnMin.Location = new Point(w - 138, 0);

        int toggleLeft = w - 138 - 16 - _overlayToggle.Width;
        var barHeight = _topBar.ClientSize.Height;
        _overlayToggle.Location = new Point(toggleLeft, (barHeight - _overlayToggle.Height) / 2);
        _overlayLabel.Location = new Point(toggleLeft - 10 - _overlayLabel.Width, (barHeight - _overlayLabel.PreferredHeight) / 2);
    }

    private void TopBar_Paint(object? sender, PaintEventArgs e)
    {
        using var pen = new Pen(Theme.Border, 1f);
        e.Graphics.DrawLine(pen, 0, _topBar.Height - 1, _topBar.Width, _topBar.Height - 1);
    }

    private void ApplySettingsToUi()
    {
        _updatingUi = true;
        _profileCombo.Items.Clear();
        foreach (var p in Settings.Profiles) _profileCombo.Items.Add(Loc.ProfileName(p.Name));
        _profileCombo.SelectedIndex = Math.Clamp(Settings.ActiveProfileIndex, 0, Settings.Profiles.Count - 1);
        _overlayToggle.Checked = Settings.OverlayEnabled;
        _updatingUi = false;
        UpdateOverlayLabel();
    }

    private void UpdateOverlayLabel()
    {
        _overlayLabel.Text = Settings.OverlayEnabled
            ? Loc.T("Прицел включён", "Crosshair on")
            : Loc.T("Прицел выключен", "Crosshair off");
        _overlayLabel.ForeColor = Settings.OverlayEnabled ? Theme.TextMuted : Theme.TextDim;
        LayoutTopBar();
        UpdateTrayText();
    }

    private void OverlayToggle_Changed(object? sender, EventArgs e)
    {
        if (_updatingUi) return;
        SetOverlayEnabled(_overlayToggle.Checked);
    }

    private void SetOverlayEnabled(bool enabled)
    {
        Settings.OverlayEnabled = enabled;
        _overlay.SetOverlayVisible(enabled && !_exiting);
        UpdateOverlayLabel();
        SaveSettingsDebounced();
    }

    private void ToggleOverlay()
    {
        bool next = !Settings.OverlayEnabled;
        _updatingUi = true;
        _overlayToggle.Checked = next;
        _updatingUi = false;
        SetOverlayEnabled(next);
    }

    private void ProfileCombo_Changed(object? sender, EventArgs e)
    {
        if (_updatingUi) return;
        int idx = _profileCombo.SelectedIndex;
        if (idx >= 0 && idx < Settings.Profiles.Count && idx != Settings.ActiveProfileIndex)
        {
            SelectProfile(idx);
        }
    }

    public void SelectProfile(int index)
    {
        if (index < 0 || index >= Settings.Profiles.Count) return;
        Settings.ActiveProfileIndex = index;

        _updatingUi = true;
        if (_profileCombo.SelectedIndex != index) _profileCombo.SelectedIndex = index;
        _updatingUi = false;

        _overlay.SetProfile(CurrentProfile);
        if (_currentPage == PageId.Editor) _editorPage.OnPageShown();
        else _editorPage.RefreshPreview();
        _galleryPage.RefreshCards(false);
        UpdateTrayText();
        SaveSettingsDebounced();
    }

    private void NextProfile()
    {
        if (Settings.Profiles.Count == 0) return;
        SelectProfile((Settings.ActiveProfileIndex + 1) % Settings.Profiles.Count);
    }

    public void NotifyProfileModified(bool rebuildGallery = false)
    {
        var p = CurrentProfile;
        if (p == null) return;

        _updatingUi = true;
        int idx = Settings.ActiveProfileIndex;
        string displayName = Loc.ProfileName(p.Name);
        if (idx >= 0 && idx < _profileCombo.Items.Count && !Equals(_profileCombo.Items[idx], displayName))
        {
            _profileCombo.Items[idx] = displayName;
        }

        _updatingUi = false;

        _overlay.SetProfile(p);
        _editorPage.RefreshPreview();
        _galleryPage.RefreshCards(rebuildGallery);
        UpdateTrayText();
        SaveSettingsDebounced();
    }

    public void AddNewProfile()
    {
        // Новый прицел продолжает игровой раздел текущего, но не копирует картинку или пиксель-арт:
        // их нельзя донастроить ползунками, поэтому для стилей Image/Pixel берём аккуратный белый крест.
        CrosshairProfile profile;
        if (CurrentProfile == null || CurrentProfile.Style is CrosshairStyle.Image or CrosshairStyle.Pixel)
        {
            profile = new CrosshairProfile
            {
                Game = GameCatalog.Of(CurrentProfile),
                Style = CrosshairStyle.Cross,
                ColorHex = "#FFFFFF",
                OutlineColorHex = "#000000",
                Thickness = 2,
                Length = 6,
                Gap = 3,
                DotSize = 0,
                OutlineThickness = 1
            };
        }
        else
        {
            profile = CurrentProfile.Clone();
        }

        profile.Author = null;
        profile.Name = MakeUniqueName(Loc.T("Новый прицел", "New crosshair"));
        Settings.Profiles.Add(profile);
        Settings.ActiveProfileIndex = Settings.Profiles.Count - 1;
        AfterStructureChange();
        ShowEditor();
    }

    public void DuplicateCurrentProfile()
    {
        var p = CurrentProfile;
        if (p == null) return;
        var copy = p.Clone();
        copy.Author = null;
        copy.Name = MakeUniqueName(p.Name + Loc.T(" копия", " copy"));
        int insertAt = Math.Clamp(Settings.ActiveProfileIndex + 1, 0, Settings.Profiles.Count);
        Settings.Profiles.Insert(insertAt, copy);
        Settings.ActiveProfileIndex = insertAt;
        AfterStructureChange();
    }

    public void DeleteCurrentProfile()
    {
        if (Settings.Profiles.Count <= 1) return;
        var p = CurrentProfile;
        if (p == null) return;

        var result = MessageBox.Show(
            this,
            Loc.T($"Удалить прицел «{p.Name}»?", $"Delete crosshair “{p.Name}”?"),
            Loc.T("Удаление прицела", "Delete crosshair"),
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (result != DialogResult.Yes) return;

        int idx = Settings.ActiveProfileIndex;
        Settings.Profiles.RemoveAt(idx);
        Settings.ActiveProfileIndex = Math.Clamp(idx, 0, Settings.Profiles.Count - 1);
        AfterStructureChange();
    }

    private string MakeUniqueName(string baseName)
    {
        string name = baseName.Trim();
        if (name.Length == 0) name = Loc.T("Прицел", "Crosshair");
        if (!Settings.Profiles.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) return name;

        int n = 2;
        while (Settings.Profiles.Any(p => p.Name.Equals($"{name} {n}", StringComparison.OrdinalIgnoreCase))) n++;
        return $"{name} {n}";
    }

    private void AfterStructureChange()
    {
        _updatingUi = true;
        _profileCombo.Items.Clear();
        foreach (var p in Settings.Profiles) _profileCombo.Items.Add(Loc.ProfileName(p.Name));
        _profileCombo.SelectedIndex = Math.Clamp(Settings.ActiveProfileIndex, 0, Settings.Profiles.Count - 1);
        _updatingUi = false;

        _overlay.SetProfile(CurrentProfile);
        _galleryPage.RefreshCards(true);
        _editorPage.BindProfile();
        UpdateTrayText();
        SaveSettingsDebounced();
    }

    public void ShowEditor()
    {
        ShowPage(PageId.Editor);
    }

    private void ShowPage(PageId page)
    {
        _currentPage = page;
        _galleryPage.Visible = page == PageId.Gallery;
        _editorPage.Visible = page == PageId.Editor;
        _hotkeysPage.Visible = page == PageId.Hotkeys;
        _cursorsPage.Visible = page == PageId.Cursors;
        _settingsPage.Visible = page == PageId.Settings;

        _navGallery.Selected = page == PageId.Gallery;
        _navEditor.Selected = page == PageId.Editor;
        _navHotkeys.Selected = page == PageId.Hotkeys;
        _navCursors.Selected = page == PageId.Cursors;
        _navSettings.Selected = page == PageId.Settings;

        // Бейдж «Новое» у раздела «Курсоры» показывается до первого открытия страницы.
        if (page == PageId.Cursors && !Settings.CursorsBadgeSeen)
        {
            Settings.CursorsBadgeSeen = true;
            _navCursors.Badge = null;
            SaveSettingsDebounced();
        }

        switch (page)
        {
            case PageId.Gallery:
                _galleryPage.OnPageShown();
                break;
            case PageId.Editor:
                _editorPage.OnPageShown();
                break;
            case PageId.Hotkeys:
                _hotkeysPage.OnPageShown();
                break;
            case PageId.Cursors:
                _cursorsPage.OnPageShown();
                break;
            case PageId.Settings:
                _settingsPage.OnPageShown();
                break;
        }
    }

    /// <summary>Применяет схему системных курсоров Windows; null — стандартные курсоры (Aero).</summary>
    public void SelectCursorScheme(CursorScheme? scheme)
    {
        if (!CursorManager.Apply(scheme, out string? error))
        {
            MessageBox.Show(
                this,
                Loc.T("Не удалось применить курсоры.\n\n", "Could not apply cursors.\n\n") + error,
                Loc.T("LiteCross — курсоры", "LiteCross — cursors"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        Settings.SelectedCursor = scheme?.Id;
        _cursorsPage.RefreshSelection();
        SaveSettingsDebounced();
    }

    public (bool ok, string message) ApplyHotkeys(string toggleName, string nextName)
    {
        Settings.ToggleHotkey = toggleName;
        Settings.NextProfileHotkey = nextName;
        UnregisterHotkeys();

        var errors = new List<string>();

        _hotkeyToggleRegistered = TryRegisterHotkey(HotkeyToggleId, toggleName);
        if (!_hotkeyToggleRegistered)
        {
            errors.Add(Loc.T($"клавиша {toggleName} уже занята другой программой",
                             $"key {toggleName} is already in use by another program"));
        }

        _hotkeyNextRegistered = TryRegisterHotkey(HotkeyNextId, nextName);
        if (!_hotkeyNextRegistered)
        {
            errors.Add(Loc.T($"клавиша {nextName} уже занята другой программой",
                             $"key {nextName} is already in use by another program"));
        }

        SaveSettingsDebounced();

        if (errors.Count > 0)
        {
            return (false, Loc.T("Не удалось назначить: ", "Could not assign: ") + string.Join("; ", errors) + ".");
        }

        return (true, Loc.T(
            $"Активно: {toggleName} — показать/скрыть прицел, {nextName} — следующий прицел.",
            $"Active: {toggleName} — show/hide crosshair, {nextName} — next crosshair."));
    }

    private bool TryRegisterHotkey(int id, string name)
    {
        if (!IsHandleCreated) return false;
        uint vk = HotkeyUtil.ToVirtualKey(name);
        if (vk == 0) return false;
        return Native.RegisterHotKey(Handle, id, Native.MOD_NOREPEAT, vk);
    }

    private void UnregisterHotkeys()
    {
        if (IsHandleCreated)
        {
            if (_hotkeyToggleRegistered) Native.UnregisterHotKey(Handle, HotkeyToggleId);
            if (_hotkeyNextRegistered) Native.UnregisterHotKey(Handle, HotkeyNextId);
        }

        _hotkeyToggleRegistered = false;
        _hotkeyNextRegistered = false;
    }

    private void RegisterHotkeysOnStartup()
    {
        var result = ApplyHotkeys(Settings.ToggleHotkey, Settings.NextProfileHotkey);
        _hotkeysPage.RefreshFromSettings();
        _hotkeysPage.SetStatus(result.message, result.ok);
    }

    public void SaveSettingsDebounced()
    {
        _savePending = true;
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void FlushSave(bool silent = false)
    {
        if (!_savePending) return;
        _savePending = false;
        _saveTimer.Stop();
        var result = SettingsStore.Save(Settings);
        if (result.Ok)
        {
            _saveErrorShown = false;
            return;
        }

        // Об ошибке записи сообщаем один раз подряд, чтобы не заваливать пользователя диалогами
        // при каждом изменении настроек; при выходе пишем только в журнал.
        if (!silent && !_saveErrorShown)
        {
            _saveErrorShown = true;
            MessageBox.Show(
                this,
                Loc.T("Не удалось сохранить настройки.\n\n", "Could not save settings.\n\n") + result.Error +
                Loc.T("\n\nИзменения останутся в силе до закрытия приложения.",
                      "\n\nThe changes will remain in effect until the app is closed."),
                Loc.T("LiteCross — сохранение настроек", "LiteCross — saving settings"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    public void ResetSettings()
    {
        UnregisterHotkeys();
        Settings = AppSettings.CreateDefault();

        var result = ApplyHotkeys(Settings.ToggleHotkey, Settings.NextProfileHotkey);
        _hotkeysPage.RefreshFromSettings();
        _hotkeysPage.SetStatus(result.message, result.ok);

        _updatingUi = true;
        _overlayToggle.Checked = Settings.OverlayEnabled;
        _profileCombo.Items.Clear();
        foreach (var p in Settings.Profiles) _profileCombo.Items.Add(Loc.ProfileName(p.Name));
        _profileCombo.SelectedIndex = 0;
        _updatingUi = false;

        _overlay.SetProfile(CurrentProfile);
        _overlay.SetOverlayVisible(Settings.OverlayEnabled && !_exiting);
        _galleryPage.RefreshCards(true);
        _editorPage.BindProfile();
        CursorManager.Apply(null, out _);
        _navCursors.Badge = Settings.CursorsBadgeSeen ? null : Loc.T("Новое", "New");
        _cursorsPage.RefreshSelection();
        _settingsPage.RefreshFromSettings();
        _hotkeysPage.RefreshFromSettings();
        UpdateOverlayLabel();
        SaveSettingsDebounced();
    }

    /// <summary>Переключает язык интерфейса (ru/en) и сразу перестраивает окно — без перезапуска.</summary>
    public void SetLanguage(string language)
    {
        string normalized = Loc.Normalize(language);
        if (string.Equals(normalized, Loc.Language, StringComparison.OrdinalIgnoreCase)) return;

        Settings.Language = normalized;
        Loc.SetLanguage(normalized);
        SaveSettingsDebounced();
        RebuildUi();
    }

    private void RebuildUi()
    {
        SuspendLayout();
        try
        {
            _root?.Dispose();
            _root = null;
            Controls.Clear();

            BuildUi();
            ApplySettingsToUi();
            _overlay.SetProfile(CurrentProfile);
            RegisterHotkeysOnStartup();
        }
        finally
        {
            ResumeLayout(true);
        }
    }

    // ---------- Трей ----------

    private void BuildTray()
    {
        _trayMenu = new ContextMenuStrip
        {
            BackColor = Theme.Surface,
            ForeColor = Theme.Text,
            ShowImageMargin = false,
            Renderer = new ToolStripProfessionalRenderer(new DarkColorTable()) { RoundedEdges = false },
            Font = Theme.FontRegular,
            Padding = new Padding(4)
        };

        _trayOpenItem = new ToolStripMenuItem(Loc.T("Открыть настройки", "Open settings"));
        _trayOpenItem.Click += (_, _) => RestoreFromTray();

        _trayToggleItem = new ToolStripMenuItem(Loc.T("Скрыть прицел", "Hide crosshair"));
        _trayToggleItem.Click += (_, _) => ToggleOverlay();

        _trayExitItem = new ToolStripMenuItem(Loc.T("Выход", "Exit"));
        _trayExitItem.Click += (_, _) => ExitApplication();

        _trayMenu.Items.Add(_trayOpenItem);
        _trayMenu.Items.Add(_trayToggleItem);
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add(_trayExitItem);
        _trayMenu.Opening += (_, _) => UpdateTrayText();

        _trayAppIcon = CreateTrayIcon();
        _trayIcon = new NotifyIcon
        {
            Icon = _trayAppIcon,
            Text = "LiteCross",
            ContextMenuStrip = _trayMenu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => RestoreFromTray();
        UpdateTrayText();
    }

    private static Icon CreateTrayIcon()
    {
        using var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using (var path = Theme.RoundedRect(new RectangleF(1f, 1f, 30f, 30f), 8f))
            using (var bg = new SolidBrush(Color.FromArgb(30, 30, 30)))
            {
                g.FillPath(bg, path);
            }

            using (var pen = new Pen(Theme.Accent, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawEllipse(pen, 9f, 9f, 14f, 14f);
                g.DrawLine(pen, 16f, 3.5f, 16f, 9f);
                g.DrawLine(pen, 16f, 23f, 16f, 28.5f);
                g.DrawLine(pen, 3.5f, 16f, 9f, 16f);
                g.DrawLine(pen, 23f, 16f, 28.5f, 16f);
            }

            using var dot = new SolidBrush(Color.White);
            g.FillEllipse(dot, 13.5f, 13.5f, 5f, 5f);
        }

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            Native.DestroyIcon(hIcon);
        }
    }

    private void UpdateTrayText()
    {
        if (_trayIcon != null)
        {
            string text = Settings.OverlayEnabled
                ? Loc.T("LiteCross — прицел включён", "LiteCross — crosshair on")
                : Loc.T("LiteCross — прицел выключен", "LiteCross — crosshair off");
            _trayIcon.Text = text.Length > 63 ? text.Substring(0, 63) : text;
        }

        if (_trayOpenItem != null) _trayOpenItem.Text = Loc.T("Открыть настройки", "Open settings");
        if (_trayExitItem != null) _trayExitItem.Text = Loc.T("Выход", "Exit");
        if (_trayToggleItem != null)
        {
            _trayToggleItem.Text = Settings.OverlayEnabled
                ? Loc.T("Скрыть прицел", "Hide crosshair")
                : Loc.T("Показать прицел", "Show crosshair");
        }
    }

    private void RestoreFromTray()
    {
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
        BringToFront();
    }

    public void ExitApplication()
    {
        _exiting = true;
        FlushSave(silent: true);
        Close();
    }

    // ---------- Окно ----------

    private void DragWindow(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || _isMaximized) return;
        Native.ReleaseCapture();
        Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, (IntPtr)Native.HTCAPTION, IntPtr.Zero);
    }

    private void ToggleMaximize()
    {
        if (!_isMaximized)
        {
            _normalBounds = Bounds;
            _isMaximized = true;
            Bounds = Screen.FromControl(this).WorkingArea;
        }
        else
        {
            _isMaximized = false;
            Bounds = _normalBounds;
        }

        _btnMax.IsRestore = _isMaximized;
        _btnMax.Invalidate();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        RegisterHotkeysOnStartup();
        _overlay.SetProfile(CurrentProfile);
        _overlay.SetOverlayVisible(Settings.OverlayEnabled);
        UpdateOverlayLabel();

        if (_startupWarning != null)
        {
            string warning = _startupWarning;
            _startupWarning = null;
            MessageBox.Show(
                this,
                warning,
                Loc.T("LiteCross — настройки", "LiteCross — settings"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Theme.Border, 1f);
        e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();
            if (id == HotkeyToggleId)
            {
                ToggleOverlay();
                return;
            }

            if (id == HotkeyNextId)
            {
                NextProfile();
                return;
            }
        }

        if (m.Msg == Native.WM_NCHITTEST)
        {
            base.WndProc(ref m);
            if (!_isMaximized && m.Result.ToInt32() == Native.HTCLIENT)
            {
                long lp = m.LParam.ToInt64();
                int sx = unchecked((short)(lp & 0xFFFF));
                int sy = unchecked((short)((lp >> 16) & 0xFFFF));
                var pt = PointToClient(new Point(sx, sy));
                const int grip = 6;

                bool left = pt.X <= grip;
                bool right = pt.X >= ClientSize.Width - grip;
                bool top = pt.Y <= grip;
                bool bottom = pt.Y >= ClientSize.Height - grip;

                if (top && left) m.Result = (IntPtr)Native.HTTOPLEFT;
                else if (top && right) m.Result = (IntPtr)Native.HTTOPRIGHT;
                else if (bottom && left) m.Result = (IntPtr)Native.HTBOTTOMLEFT;
                else if (bottom && right) m.Result = (IntPtr)Native.HTBOTTOMRIGHT;
                else if (left) m.Result = (IntPtr)Native.HTLEFT;
                else if (right) m.Result = (IntPtr)Native.HTRIGHT;
                else if (top) m.Result = (IntPtr)Native.HTTOP;
                else if (bottom) m.Result = (IntPtr)Native.HTBOTTOM;
            }

            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_exiting && e.CloseReason == CloseReason.UserClosing && Settings.CloseToTray)
        {
            e.Cancel = true;
            Hide();
            if (!_trayBalloonShown && _trayIcon != null)
            {
                _trayBalloonShown = true;
                _trayIcon.ShowBalloonTip(
                    2500,
                    "LiteCross",
                    Loc.T(
                        "Приложение свёрнуто в трей. Прицел продолжает работать. Кликни по иконке в трее, чтобы открыть настройки.",
                        "The app is minimized to the tray. The crosshair keeps working. Click the tray icon to open settings."),
                    ToolTipIcon.None);
            }

            return;
        }

        UnregisterHotkeys();
        FlushSave(silent: true);
        _overlay.SetOverlayVisible(false);
        _trayIcon?.Dispose();
        _trayIcon = null;
        _trayMenu?.Dispose();
        _trayMenu = null;
        _trayAppIcon?.Dispose();
        _trayAppIcon = null;
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _overlay.Dispose();
        base.OnFormClosed(e);
    }

    private sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Theme.Surface;
        public override Color ImageMarginGradientBegin => Theme.Surface;
        public override Color ImageMarginGradientMiddle => Theme.Surface;
        public override Color ImageMarginGradientEnd => Theme.Surface;
        public override Color MenuBorder => Theme.BorderLight;
        public override Color MenuItemSelected => Theme.SurfaceLight;
        public override Color MenuItemSelectedGradientBegin => Theme.SurfaceLight;
        public override Color MenuItemSelectedGradientEnd => Theme.SurfaceLight;
        public override Color MenuItemBorder => Theme.SurfaceLight;
        public override Color SeparatorDark => Theme.Border;
        public override Color SeparatorLight => Theme.Border;
    }
}
