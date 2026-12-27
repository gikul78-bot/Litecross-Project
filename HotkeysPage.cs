namespace LiteCross;

public sealed class HotkeysPage : UserControl
{
    private readonly MainForm _owner;
    private readonly DarkComboBox _toggleCombo = new();
    private readonly DarkComboBox _nextCombo = new();
    private readonly Label _status;
    private readonly List<SectionPanel> _sections = new();
    private bool _binding;

    public HotkeysPage(MainForm owner)
    {
        _owner = owner;
        BackColor = Theme.Bg;
        AutoScroll = true;
        Padding = new Padding(24, 20, 24, 20);

        var title = new Label
        {
            Text = Loc.T("Горячие клавиши", "Hotkeys"),
            Font = Theme.FontTitle,
            ForeColor = Theme.Text,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(24, 20)
        };
        var subtitle = new Label
        {
            Text = Loc.T("Клавиши работают глобально, в том числе когда окно свёрнуто в трей.",
                         "The keys work globally, even when the window is minimized to the tray."),
            Font = Theme.FontRegular,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(25, 56)
        };
        Controls.Add(title);
        Controls.Add(subtitle);

        int y = 92;

        // 1. Управление
        var s1 = new SectionPanel(Loc.T("Управление с клавиатуры", "Keyboard controls"), 164)
        {
            Location = new Point(0, y),
            Width = 800
        };

        _toggleCombo.Location = new Point(330, 40);
        _toggleCombo.Size = new Size(150, 28);
        _toggleCombo.DropDownWidth = 150;
        _toggleCombo.Items.AddRange(HotkeyUtil.Names.Cast<object>().ToArray());
        _toggleCombo.SelectedIndexChanged += HotkeyCombo_Changed;

        _nextCombo.Location = new Point(330, 84);
        _nextCombo.Size = new Size(150, 28);
        _nextCombo.DropDownWidth = 150;
        _nextCombo.Items.AddRange(HotkeyUtil.Names.Cast<object>().ToArray());
        _nextCombo.SelectedIndexChanged += HotkeyCombo_Changed;

        _status = new Label
        {
            Text = Loc.T("Хоткеи регистрируются…", "Registering hotkeys…"),
            Font = Theme.FontSmall,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Surface,
            AutoSize = false,
            Location = new Point(16, 126),
            Size = new Size(768, 22),
            TextAlign = ContentAlignment.MiddleLeft,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            UseMnemonic = false
        };

        s1.Controls.Add(MakeLabel(Loc.T("Показать / скрыть прицел", "Show / hide crosshair"), Theme.FontRegular, Theme.Text, 16, 42, 300, 24));
        s1.Controls.Add(_toggleCombo);
        s1.Controls.Add(MakeLabel(Loc.T("Следующий прицел", "Next crosshair"), Theme.FontRegular, Theme.Text, 16, 86, 300, 24));
        s1.Controls.Add(_nextCombo);
        s1.Controls.Add(_status);
        AddSection(s1, ref y);

        // 2. Как это работает
        var s2 = new SectionPanel(Loc.T("Как это работает", "How it works"), 148)
        {
            Location = new Point(0, y),
            Width = 800
        };
        string[] tips =
        {
            Loc.T("• Глобальные клавиши срабатывают, даже когда игра в фокусе или окно свёрнуто в трей.",
                  "• Global hotkeys work even when the game is focused or the window is minimized to the tray."),
            Loc.T("• Прицел рисуется в отдельном прозрачном окне поверх всех окон и не забирает фокус.",
                  "• The crosshair is drawn in a separate transparent window on top of all windows and never takes focus."),
            Loc.T("• Если прицел не виден в игре — переключи игру в режим «окно без рамки» (borderless).",
                  "• If the crosshair is not visible in a game, switch the game to borderless windowed mode."),
            Loc.T("• «Следующий прицел» переключает профили по кругу — удобно для разных ситуаций.",
                  "• “Next crosshair” cycles through profiles in a loop — handy for different situations.")
        };
        for (int i = 0; i < tips.Length; i++)
        {
            var lbl = MakeLabel(tips[i], Theme.FontRegular, i == 0 ? Theme.Text : Theme.TextMuted, 16, 42 + i * 24, 768, 22);
            lbl.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            s2.Controls.Add(lbl);
        }

        AddSection(s2, ref y);

        // 3. Безопасность
        var s3 = new SectionPanel(Loc.T("Безопасность и античит", "Safety & anti-cheat"), 222)
        {
            Location = new Point(0, y),
            Width = 800
        };
        string[] safety =
        {
            Loc.T("Приложение работает как внешний оверлей и не вмешивается в игру:",
                  "The app works as an external overlay and never interferes with the game:"),
            Loc.T("• не внедряется в процессы игры и не читает память;",
                  "• does not inject into game processes or read memory;"),
            Loc.T("• не использует хуки, драйверы и обход античита;",
                  "• does not use hooks, drivers or anti-cheat bypasses;"),
            Loc.T("• не изменяет файлы игры;",
                  "• does not modify game files;"),
            Loc.T("• окно прицела прозрачно для кликов и не перехватывает ввод.",
                  "• the crosshair window is click-through and never captures input.")
        };
        for (int i = 0; i < safety.Length; i++)
        {
            var lbl = MakeLabel(safety[i], i == 0 ? Theme.FontMedium : Theme.FontRegular,
                i == 0 ? Theme.Text : Theme.TextMuted, 16, 42 + i * 24, 768, 22);
            lbl.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            s3.Controls.Add(lbl);
        }

        var warn = MakeLabel(
            Loc.T(
                "Ни одно стороннее приложение не может гарантировать отсутствие бана — соблюдай правила игры и используй осознанно.",
                "No third-party app can guarantee that a ban will not happen — follow the game rules and use it responsibly."),
            Theme.FontSmall, Theme.TextDim, 16, 178, 768, 34);
        warn.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        s3.Controls.Add(warn);

        AddSection(s3, ref y);

        Resize += (_, _) => LayoutSections();
        LayoutSections();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.TryEnableDarkScrollbars(this);
    }

    private static Label MakeLabel(string text, Font font, Color color, int x, int y, int w, int h)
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
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
    }

    private void AddSection(SectionPanel section, ref int y)
    {
        _sections.Add(section);
        section.Left = Padding.Left;
        Controls.Add(section);
        y += section.Height + 12;
    }

    private void LayoutSections()
    {
        int w = Math.Max(600, ClientSize.Width - Padding.Horizontal - 2);
        foreach (var s in _sections)
        {
            s.Left = Padding.Left;
            s.Width = w;
        }
    }

    private void HotkeyCombo_Changed(object? sender, EventArgs e)
    {
        if (_binding) return;
        string? toggle = _toggleCombo.SelectedItem as string;
        string? next = _nextCombo.SelectedItem as string;
        if (!HotkeyUtil.IsValid(toggle) || !HotkeyUtil.IsValid(next)) return;

        var result = _owner.ApplyHotkeys(toggle!, next!);
        SetStatus(result.message, result.ok);
    }

    public void SetStatus(string message, bool ok)
    {
        _status.Text = message;
        _status.ForeColor = ok ? Theme.Green : Theme.Danger;
    }

    public void RefreshFromSettings()
    {
        _binding = true;
        _toggleCombo.SelectedItem = _owner.Settings.ToggleHotkey;
        _nextCombo.SelectedItem = _owner.Settings.NextProfileHotkey;
        if (_toggleCombo.SelectedIndex < 0) _toggleCombo.SelectedIndex = 7;
        if (_nextCombo.SelectedIndex < 0) _nextCombo.SelectedIndex = 8;
        _binding = false;
    }

    public void OnPageShown()
    {
        RefreshFromSettings();
    }
}
