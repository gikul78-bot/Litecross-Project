namespace LiteCross;

public sealed class EditorPage : UserControl
{
    private static readonly (string Name, string Hex)[] Palette =
    {
        ("Зелёный", "#3DFF8B"),
        ("Голубой", "#22E6FF"),
        ("Белый", "#FFFFFF"),
        ("Жёлтый", "#FFE14D"),
        ("Оранжевый", "#FF9F1C"),
        ("Красный", "#FF4D4D"),
        ("Розовый", "#FF4FD8"),
        ("Фиолетовый", "#B388FF")
    };

    private readonly MainForm _owner;
    private readonly CrosshairPreview _preview = new() { Dock = DockStyle.Fill };
    private readonly FlowLayoutPanel _side;
    private readonly List<SectionPanel> _sections = new();
    private DarkTextBox _nameBox = null!;
    private DarkComboBox _gameCombo = null!;
    private DarkComboBox _styleCombo = null!;
    private RoundedButton _mainColorBtn = null!;
    private RoundedButton _outlineColorBtn = null!;
    private RoundedButton _dotColorBtn = null!;
    private RoundedButton _dupBtn = null!;
    private RoundedButton _delBtn = null!;
    private readonly List<ColorSwatch> _colorSwatches = new();
    private ColorSwatch _blackSwatch = null!;
    private ColorSwatch _whiteSwatch = null!;
    private readonly Dictionary<string, CustomSlider> _sliders = new();
    private readonly Dictionary<string, Label> _valueLabels = new();
    private DarkComboBox _monitorCombo = null!;
    private NumericUpDown _offsetX = null!;
    private NumericUpDown _offsetY = null!;
    private List<Screen> _screens = new();
    private bool _binding;

    public EditorPage(MainForm owner)
    {
        _owner = owner;
        BackColor = Theme.Bg;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(24, 20, 24, 20),
            BackColor = Theme.Bg
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 392));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var left = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Bg,
            Margin = new Padding(0, 0, 14, 0)
        };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var header = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
        header.Controls.Add(new Label
        {
            Text = Loc.T("Редактор прицела", "Crosshair editor"),
            Font = Theme.FontTitle,
            ForeColor = Theme.Text,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(0, 2)
        });
        var subtitle = new Label
        {
            Text = Loc.T("Изменения сразу видны на экране и сохраняются автоматически.",
                         "Changes appear on screen instantly and are saved automatically."),
            Font = Theme.FontRegular,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Bg,
            AutoSize = false,
            Location = new Point(2, 36),
            Size = new Size(470, 22),
            AutoEllipsis = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            UseMnemonic = false
        };
        header.Controls.Add(subtitle);
        left.Controls.Add(header, 0, 0);
        left.Controls.Add(_preview, 0, 1);

        _side = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Theme.Bg,
            Padding = new Padding(8, 0, 4, 0),
            Margin = Padding.Empty
        };
        _side.Resize += (_, _) => LayoutSections();
        _side.HandleCreated += (_, _) => Native.TryEnableDarkScrollbars(_side);

        BuildProfileSection();
        BuildStyleSection();
        BuildGeometrySection();
        BuildPositionSection();

        root.Controls.Add(left, 0, 0);
        root.Controls.Add(_side, 1, 0);
        Controls.Add(root);

        LayoutSections();
    }

    private static Label MakeLabel(string text, Font font, Color color, int x, int y, int w, int h,
        ContentAlignment align = ContentAlignment.MiddleLeft)
    {
        return new Label
        {
            Text = text,
            Font = font,
            ForeColor = color,
            BackColor = Theme.Surface,
            AutoSize = false,
            Location = new Point(x, y),
            Size = new Size(w, h),
            TextAlign = align,
            UseMnemonic = false
        };
    }

    private void LayoutSections()
    {
        if (_side.ClientSize.Width < 120) return;
        int w = Math.Max(340, _side.ClientSize.Width - _side.Padding.Horizontal - 2);
        foreach (var s in _sections) s.Width = w;
    }

    private void AddSection(SectionPanel section)
    {
        _sections.Add(section);
        _side.Controls.Add(section);
    }

    private void BuildProfileSection()
    {
        var s = new SectionPanel(Loc.T("Профиль", "Profile"), 208);

        _nameBox = new DarkTextBox
        {
            Location = new Point(16, 58),
            Size = new Size(324, 36),
            Placeholder = Loc.T("Название прицела", "Crosshair name"),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        _nameBox.TextChanged += NameBox_TextChanged;
        _nameBox.Leave += NameBox_Leave;

        // Игровой раздел профиля: по нему прицел попадает в раздел галереи (Rust, Fortnite, Rob Run, Разное).
        _gameCombo = new DarkComboBox
        {
            Location = new Point(16, 120),
            Size = new Size(324, 28),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        foreach (string game in GameCatalog.Games) _gameCombo.Items.Add(GameCatalog.DisplayName(game));
        _gameCombo.SelectedIndexChanged += GameCombo_Changed;

        _dupBtn = new RoundedButton
        {
            Text = Loc.T("Дублировать", "Duplicate"),
            Location = new Point(16, 162),
            Size = new Size(156, 32),
            FillColor = Theme.SurfaceLight,
            HoverColor = Theme.SurfaceHover,
            PressedColor = Theme.BorderLight,
            BorderColor = Theme.BorderLight,
            TextColor = Theme.Text
        };
        _dupBtn.Click += (_, _) => _owner.DuplicateCurrentProfile();

        _delBtn = new RoundedButton
        {
            Text = Loc.T("Удалить", "Delete"),
            Location = new Point(356 - 16 - 156, 162),
            Size = new Size(156, 32),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            FillColor = Theme.Surface,
            HoverColor = Theme.SurfaceHover,
            PressedColor = Theme.SurfaceLight,
            BorderColor = Theme.BorderLight,
            TextColor = Theme.Danger
        };
        _delBtn.Click += (_, _) => _owner.DeleteCurrentProfile();

        s.Controls.Add(MakeLabel(Loc.T("Название", "Name"), Theme.FontSmall, Theme.TextMuted, 16, 38, 200, 18));
        s.Controls.Add(_nameBox);
        s.Controls.Add(MakeLabel(Loc.T("Игра (раздел галереи)", "Game (gallery section)"), Theme.FontSmall, Theme.TextMuted, 16, 100, 260, 18));
        s.Controls.Add(_gameCombo);
        s.Controls.Add(_dupBtn);
        s.Controls.Add(_delBtn);
        AddSection(s);
    }

    private void GameCombo_Changed(object? sender, EventArgs e)
    {
        if (_binding) return;
        var p = _owner.CurrentProfile;
        if (p == null) return;
        int idx = _gameCombo.SelectedIndex;
        if (idx < 0 || idx >= GameCatalog.Games.Length) return;
        string game = GameCatalog.Games[idx];
        if (string.Equals(p.Game, game, StringComparison.Ordinal)) return;
        p.Game = game;
        // Раздел изменился — галерею нужно пересобрать, чтобы карточка переехала в свой раздел.
        _owner.NotifyProfileModified(true);
    }

    private void BuildStyleSection()
    {
        var s = new SectionPanel(Loc.T("Форма и цвет", "Shape & color"), 318);

        _styleCombo = new DarkComboBox
        {
            Location = new Point(16, 58),
            Size = new Size(324, 28),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        foreach (var style in CrosshairStyleInfo.All) _styleCombo.Items.Add(style.DisplayName());
        _styleCombo.SelectedIndexChanged += StyleCombo_Changed;

        for (int i = 0; i < Palette.Length; i++)
        {
            var hex = Palette[i].Hex;
            var swatch = new ColorSwatch
            {
                SwatchColor = Theme.ParseColor(hex, Color.White),
                Location = new Point(16 + i * 27, 116)
            };
            swatch.Click += (_, _) => SetMainColor(hex);
            _colorSwatches.Add(swatch);
            s.Controls.Add(swatch);
        }

        _mainColorBtn = new RoundedButton
        {
            Location = new Point(236, 114),
            Size = new Size(104, 28),
            CornerRadius = 6,
            BorderColor = Theme.BorderLight,
            Font = Theme.FontSmall
        };
        _mainColorBtn.Click += (_, _) => PickColor(false);

        _blackSwatch = new ColorSwatch
        {
            SwatchColor = Color.Black,
            Location = new Point(16, 172)
        };
        _blackSwatch.Click += (_, _) => SetOutlineColor("#000000");

        _whiteSwatch = new ColorSwatch
        {
            SwatchColor = Color.White,
            Location = new Point(43, 172)
        };
        _whiteSwatch.Click += (_, _) => SetOutlineColor("#FFFFFF");

        _outlineColorBtn = new RoundedButton
        {
            Location = new Point(76, 170),
            Size = new Size(264, 28),
            CornerRadius = 6,
            BorderColor = Theme.BorderLight,
            Font = Theme.FontSmall,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        _outlineColorBtn.Click += (_, _) => PickColor(true);

        _dotColorBtn = new RoundedButton
        {
            Location = new Point(16, 224),
            Size = new Size(324, 28),
            CornerRadius = 6,
            BorderColor = Theme.BorderLight,
            Font = Theme.FontSmall,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        _dotColorBtn.Click += (_, _) => PickDotColor();

        var hint = MakeLabel(
            Loc.T(
                "Доп. цвет — точка, ядро креста или крест на диске. Обводка помогает видеть прицел на любом фоне.",
                "Extra color is used for the dot, the cross core or the disc cross. The outline keeps the crosshair visible on any background."),
            Theme.FontSmall, Theme.TextDim, 16, 258, 324, 50);
        hint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        s.Controls.Add(MakeLabel(Loc.T("Форма", "Shape"), Theme.FontSmall, Theme.TextMuted, 16, 38, 100, 18));
        s.Controls.Add(_styleCombo);
        s.Controls.Add(MakeLabel(Loc.T("Цвет прицела", "Crosshair color"), Theme.FontSmall, Theme.TextMuted, 16, 96, 160, 18));
        s.Controls.Add(_mainColorBtn);
        s.Controls.Add(MakeLabel(Loc.T("Обводка", "Outline"), Theme.FontSmall, Theme.TextMuted, 16, 152, 120, 18));
        s.Controls.Add(_blackSwatch);
        s.Controls.Add(_whiteSwatch);
        s.Controls.Add(_outlineColorBtn);
        s.Controls.Add(MakeLabel(Loc.T("Доп. цвет (точка / ядро)", "Extra color (dot / core)"), Theme.FontSmall, Theme.TextMuted, 16, 206, 240, 18));
        s.Controls.Add(_dotColorBtn);
        s.Controls.Add(hint);
        AddSection(s);
    }

    private void BuildGeometrySection()
    {
        var s = new SectionPanel(Loc.T("Геометрия", "Geometry"), 262);
        int y = 36;
        AddSliderRow(s, "thickness", Loc.T("Толщина", "Thickness"), 1, 12, y);
        y += 36;
        AddSliderRow(s, "length", Loc.T("Длина", "Length"), 0, 40, y);
        y += 36;
        AddSliderRow(s, "gap", Loc.T("Зазор", "Gap"), 0, 30, y);
        y += 36;
        AddSliderRow(s, "dot", Loc.T("Точка", "Dot"), 0, 40, y);
        y += 36;
        AddSliderRow(s, "outline", Loc.T("Обводка", "Outline"), 0, 6, y);
        y += 36;
        AddSliderRow(s, "opacity", Loc.T("Прозрачность", "Opacity"), 10, 100, y);
        AddSection(s);
    }

    private void AddSliderRow(SectionPanel section, string key, string label, int min, int max, int y)
    {
        var lbl = MakeLabel(label, Theme.FontRegular, Theme.Text, 16, y + 4, 110, 22);
        var slider = new CustomSlider
        {
            Minimum = min,
            Maximum = max,
            Location = new Point(130, y),
            Size = new Size(162, 28),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        var valueLabel = MakeLabel("", Theme.FontMedium, Theme.Text, 298, y + 4, 42, 22, ContentAlignment.MiddleRight);
        valueLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        slider.ValueChanged += (_, _) =>
        {
            if (_binding) return;
            UpdateValueLabel(key, slider.Value);
            ApplySlider(key, slider.Value);
            _owner.NotifyProfileModified();
        };

        _sliders[key] = slider;
        _valueLabels[key] = valueLabel;
        section.Controls.Add(lbl);
        section.Controls.Add(slider);
        section.Controls.Add(valueLabel);
    }

    private void BuildPositionSection()
    {
        var s = new SectionPanel(Loc.T("Положение на экране", "Position on screen"), 202);

        _monitorCombo = new DarkComboBox
        {
            Location = new Point(16, 58),
            Size = new Size(324, 28),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        _monitorCombo.SelectedIndexChanged += MonitorCombo_Changed;

        _offsetX = new NumericUpDown
        {
            Location = new Point(16, 116),
            Size = new Size(150, 26),
            Minimum = -2000,
            Maximum = 2000,
            BackColor = Theme.Surface,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.FontRegular
        };
        _offsetX.ValueChanged += Offset_Changed;

        _offsetY = new NumericUpDown
        {
            Location = new Point(190, 116),
            Size = new Size(150, 26),
            Minimum = -2000,
            Maximum = 2000,
            BackColor = Theme.Surface,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.FontRegular,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        _offsetY.ValueChanged += Offset_Changed;

        var hint = MakeLabel(
            Loc.T("0 — центр экрана. Смещение в пикселях с учётом масштаба Windows.",
                  "0 is the screen center. Offset is in pixels, scaled by the Windows display scale."),
            Theme.FontSmall, Theme.TextDim, 16, 150, 324, 36);
        hint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        var yLbl = MakeLabel(Loc.T("Смещение Y", "Offset Y"), Theme.FontSmall, Theme.TextMuted, 190, 96, 150, 18);
        yLbl.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        s.Controls.Add(MakeLabel(Loc.T("Экран", "Monitor"), Theme.FontSmall, Theme.TextMuted, 16, 38, 100, 18));
        s.Controls.Add(_monitorCombo);
        s.Controls.Add(MakeLabel(Loc.T("Смещение X", "Offset X"), Theme.FontSmall, Theme.TextMuted, 16, 96, 150, 18));
        s.Controls.Add(yLbl);
        s.Controls.Add(_offsetX);
        s.Controls.Add(_offsetY);
        s.Controls.Add(hint);
        AddSection(s);
    }

    private void UpdateValueLabel(string key, int value)
    {
        if (!_valueLabels.TryGetValue(key, out var label)) return;
        label.Text = key == "opacity" ? $"{value}%" : $"{value} px";
    }

    private void ApplySlider(string key, int value)
    {
        var p = _owner.CurrentProfile;
        if (p == null) return;
        switch (key)
        {
            case "thickness": p.Thickness = value; break;
            case "length": p.Length = value; break;
            case "gap": p.Gap = value; break;
            case "dot": p.DotSize = value; break;
            case "outline": p.OutlineThickness = value; break;
            case "opacity": p.Opacity = value; break;
        }
    }

    private void NameBox_TextChanged(object? sender, EventArgs e)
    {
        if (_binding) return;
        var p = _owner.CurrentProfile;
        if (p == null) return;
        p.Name = string.IsNullOrWhiteSpace(_nameBox.Text) ? Loc.T("Без названия", "Untitled") : _nameBox.Text.Trim();
        _owner.NotifyProfileModified();
    }

    private void NameBox_Leave(object? sender, EventArgs e)
    {
        if (_binding) return;
        var p = _owner.CurrentProfile;
        if (p == null) return;
        _binding = true;
        _nameBox.Text = Loc.ProfileName(p.Name);
        _binding = false;
    }

    private void StyleCombo_Changed(object? sender, EventArgs e)
    {
        if (_binding) return;
        var p = _owner.CurrentProfile;
        if (p == null) return;
        int idx = _styleCombo.SelectedIndex;
        if (idx < 0 || idx >= CrosshairStyleInfo.All.Length) return;

        p.Style = CrosshairStyleInfo.All[idx];
        if (p.Style == CrosshairStyle.Dot && p.DotSize == 0)
        {
            p.DotSize = 6;
            _binding = true;
            _sliders["dot"].Value = 6;
            UpdateValueLabel("dot", 6);
            _binding = false;
        }
        else if (p.Style == CrosshairStyle.DiscCross && p.DotSize < 10)
        {
            p.DotSize = 24;
            _binding = true;
            _sliders["dot"].Value = 24;
            UpdateValueLabel("dot", 24);
            _binding = false;
        }

        _owner.NotifyProfileModified();
    }

    private void PickDotColor()
    {
        var p = _owner.CurrentProfile;
        if (p == null) return;
        string currentHex = string.IsNullOrWhiteSpace(p.DotColorHex) ? p.ColorHex : p.DotColorHex!;

        using var dialog = new ColorDialog
        {
            Color = Theme.ParseColor(currentHex, Color.White),
            FullOpen = true,
            AnyColor = true
        };

        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        p.DotColorHex = Theme.ToHex(dialog.Color);
        UpdateColorUi(p);
        _owner.NotifyProfileModified();
    }

    private void PickColor(bool outline)
    {
        var p = _owner.CurrentProfile;
        if (p == null) return;
        string currentHex = outline ? p.OutlineColorHex : p.ColorHex;

        using var dialog = new ColorDialog
        {
            Color = Theme.ParseColor(currentHex, outline ? Color.Black : Theme.Green),
            FullOpen = true,
            AnyColor = true
        };

        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        string hex = Theme.ToHex(dialog.Color);
        if (outline) p.OutlineColorHex = hex;
        else p.ColorHex = hex;
        UpdateColorUi(p);
        _owner.NotifyProfileModified();
    }

    private void SetMainColor(string hex)
    {
        var p = _owner.CurrentProfile;
        if (p == null) return;
        p.ColorHex = Theme.NormalizeHex(hex, "#3DFF8B");
        UpdateColorUi(p);
        _owner.NotifyProfileModified();
    }

    private void SetOutlineColor(string hex)
    {
        var p = _owner.CurrentProfile;
        if (p == null) return;
        p.OutlineColorHex = Theme.NormalizeHex(hex, "#000000");
        UpdateColorUi(p);
        _owner.NotifyProfileModified();
    }

    private void UpdateColorUi(CrosshairProfile p)
    {
        string mainHex = Theme.NormalizeHex(p.ColorHex, "#3DFF8B");
        string outlineHex = Theme.NormalizeHex(p.OutlineColorHex, "#000000");
        Color main = Theme.ParseColor(mainHex, Theme.Green);
        Color outline = Theme.ParseColor(outlineHex, Color.Black);

        _mainColorBtn.FillColor = main;
        _mainColorBtn.HoverColor = Theme.Blend(main, Color.White, 0.12f);
        _mainColorBtn.PressedColor = Theme.Blend(main, Color.Black, 0.15f);
        _mainColorBtn.TextColor = Theme.ContrastText(main);
        _mainColorBtn.Text = mainHex;
        _mainColorBtn.Invalidate();

        _outlineColorBtn.FillColor = outline;
        _outlineColorBtn.HoverColor = Theme.Blend(outline, Color.White, 0.12f);
        _outlineColorBtn.PressedColor = Theme.Blend(outline, Color.Black, 0.15f);
        _outlineColorBtn.TextColor = Theme.ContrastText(outline);
        _outlineColorBtn.Text = outlineHex;
        _outlineColorBtn.Invalidate();

        bool autoDot = string.IsNullOrWhiteSpace(p.DotColorHex);
        string dotHex = autoDot ? mainHex : Theme.NormalizeHex(p.DotColorHex, "#FFFFFF");
        Color dotColor = Theme.ParseColor(dotHex, Color.White);
        _dotColorBtn.FillColor = dotColor;
        _dotColorBtn.HoverColor = Theme.Blend(dotColor, Color.White, 0.12f);
        _dotColorBtn.PressedColor = Theme.Blend(dotColor, Color.Black, 0.15f);
        _dotColorBtn.TextColor = Theme.ContrastText(dotColor);
        _dotColorBtn.Text = autoDot ? Loc.T("как основной цвет", "same as main color") : dotHex;
        _dotColorBtn.Invalidate();

        for (int i = 0; i < _colorSwatches.Count; i++)
        {
            _colorSwatches[i].Selected = string.Equals(Palette[i].Hex, mainHex, StringComparison.OrdinalIgnoreCase);
        }

        _blackSwatch.Selected = string.Equals(outlineHex, "#000000", StringComparison.OrdinalIgnoreCase);
        _whiteSwatch.Selected = string.Equals(outlineHex, "#FFFFFF", StringComparison.OrdinalIgnoreCase);
    }

    private void MonitorCombo_Changed(object? sender, EventArgs e)
    {
        if (_binding) return;
        var p = _owner.CurrentProfile;
        if (p == null) return;
        int idx = _monitorCombo.SelectedIndex;
        if (idx < 0 || idx >= _screens.Count) return;
        p.MonitorDeviceName = _screens[idx].DeviceName;
        _owner.NotifyProfileModified();
    }

    private void Offset_Changed(object? sender, EventArgs e)
    {
        if (_binding) return;
        var p = _owner.CurrentProfile;
        if (p == null) return;
        p.OffsetX = (int)_offsetX.Value;
        p.OffsetY = (int)_offsetY.Value;
        _owner.NotifyProfileModified();
    }

    public void BindProfile()
    {
        var p = _owner.CurrentProfile;
        if (p == null) return;

        _binding = true;

        _nameBox.Text = Loc.ProfileName(p.Name);
        _gameCombo.SelectedIndex = Math.Max(0, Array.IndexOf(GameCatalog.Games, GameCatalog.Of(p)));
        _styleCombo.SelectedIndex = Math.Max(0, Array.IndexOf(CrosshairStyleInfo.All, p.Style));

        _sliders["thickness"].Value = p.Thickness;
        _sliders["length"].Value = p.Length;
        _sliders["gap"].Value = p.Gap;
        _sliders["dot"].Value = p.DotSize;
        _sliders["outline"].Value = p.OutlineThickness;
        _sliders["opacity"].Value = p.Opacity;
        foreach (var kv in _sliders) UpdateValueLabel(kv.Key, kv.Value.Value);

        UpdateColorUi(p);

        _screens = Screen.AllScreens.ToList();
        _monitorCombo.Items.Clear();
        for (int i = 0; i < _screens.Count; i++)
        {
            var screen = _screens[i];
            string name = screen.Primary ? Loc.T("Основной", "Primary") : Loc.T($"Экран {i + 1}", $"Display {i + 1}");
            _monitorCombo.Items.Add($"{name} · {screen.Bounds.Width}×{screen.Bounds.Height}");
        }

        int monitorIndex = _screens.FindIndex(s => s.DeviceName == p.MonitorDeviceName);
        if (monitorIndex < 0) monitorIndex = _screens.FindIndex(s => s.Primary);
        if (monitorIndex < 0) monitorIndex = 0;
        _monitorCombo.SelectedIndex = _screens.Count > 0 ? monitorIndex : -1;

        _offsetX.Value = Math.Clamp(p.OffsetX, (int)_offsetX.Minimum, (int)_offsetX.Maximum);
        _offsetY.Value = Math.Clamp(p.OffsetY, (int)_offsetY.Minimum, (int)_offsetY.Maximum);

        _delBtn.Enabled = _owner.Settings.Profiles.Count > 1;

        _binding = false;

        _preview.Profile = p;
        _preview.Invalidate();
    }

    public void RefreshPreview()
    {
        _preview.Profile = _owner.CurrentProfile;
        _preview.Invalidate();
    }

    public void OnPageShown()
    {
        BindProfile();
    }
}
