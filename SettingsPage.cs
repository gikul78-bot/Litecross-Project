using System.Diagnostics;

namespace LiteCross;

public sealed class SettingsPage : UserControl
{
    private readonly MainForm _owner;
    private readonly ToggleSwitch _trayToggle;
    private readonly RoundedButton _langRu;
    private readonly RoundedButton _langEn;
    private readonly List<SectionPanel> _sections = new();
    private bool _binding;

    public SettingsPage(MainForm owner)
    {
        _owner = owner;
        BackColor = Theme.Bg;
        AutoScroll = true;
        Padding = new Padding(24, 20, 24, 20);

        var title = new Label
        {
            Text = Loc.T("Настройки", "Settings"),
            Font = Theme.FontTitle,
            ForeColor = Theme.Text,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(24, 20)
        };
        var subtitle = new Label
        {
            Text = Loc.T("Поведение, файлы настроек и информация о программе.",
                         "Behavior, settings files and app info."),
            Font = Theme.FontRegular,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(25, 56)
        };
        Controls.Add(title);
        Controls.Add(subtitle);

        int y = 92;

        // 1. Язык интерфейса
        var s0 = new SectionPanel(Loc.T("Язык интерфейса", "Interface language"), 132)
        {
            Location = new Point(0, y),
            Width = 800
        };

        s0.Controls.Add(MakeLabel(Loc.T("Язык", "Language"), Theme.FontRegular, Theme.Text, 16, 46, 300, 24));
        var langDesc = MakeLabel(
            Loc.T("Применяется сразу — перезапуск не нужен.", "Applies immediately — no restart needed."),
            Theme.FontSmall, Theme.TextMuted, 16, 72, 480, 20);
        langDesc.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        s0.Controls.Add(langDesc);

        _langRu = MakeLanguageButton("Русский");
        _langEn = MakeLanguageButton("English");
        // Кнопки прижаты к правому краю секции: English — справа, Русский — левее.
        _langEn.Location = new Point(800 - 16 - 120, 41);
        _langRu.Location = new Point(_langEn.Left - 8 - 120, 41);
        _langRu.Click += (_, _) => SwitchLanguage(Loc.Russian);
        _langEn.Click += (_, _) => SwitchLanguage(Loc.English);
        s0.Controls.Add(_langRu);
        s0.Controls.Add(_langEn);
        AddSection(s0, ref y);

        // 2. Поведение
        var s1 = new SectionPanel(Loc.T("Поведение", "Behavior"), 132)
        {
            Location = new Point(0, y),
            Width = 800
        };

        s1.Controls.Add(MakeLabel(Loc.T("Закрывать окно в трей", "Close window to tray"), Theme.FontRegular, Theme.Text, 16, 46, 400, 24));
        var desc = MakeLabel(
            Loc.T("Прицел продолжит работать, пока приложение находится в трее.",
                  "The crosshair keeps working while the app stays in the tray."),
            Theme.FontSmall, Theme.TextMuted, 16, 72, 700, 20);
        desc.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        s1.Controls.Add(desc);

        _trayToggle = new ToggleSwitch
        {
            Location = new Point(800 - 16 - 52, 44),
            Size = new Size(52, 28),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        _trayToggle.CheckedChanged += (_, _) =>
        {
            if (_binding) return;
            _owner.Settings.CloseToTray = _trayToggle.Checked;
            _owner.SaveSettingsDebounced();
        };
        s1.Controls.Add(_trayToggle);
        AddSection(s1, ref y);

        // 3. Данные
        var s2 = new SectionPanel(Loc.T("Настройки и данные", "Settings & data"), 178)
        {
            Location = new Point(0, y),
            Width = 800
        };

        var pathLabel = MakeLabel(
            Loc.T($"Файл настроек: {SettingsStore.FilePath}", $"Settings file: {SettingsStore.FilePath}"),
            Theme.FontSmall, Theme.TextMuted, 16, 44, 768, 22);
        pathLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        s2.Controls.Add(pathLabel);

        var openBtn = new RoundedButton
        {
            Text = Loc.T("Открыть папку", "Open folder"),
            Location = new Point(16, 80),
            Size = new Size(150, 34),
            FillColor = Theme.SurfaceLight,
            HoverColor = Theme.SurfaceHover,
            PressedColor = Theme.BorderLight,
            BorderColor = Theme.BorderLight,
            TextColor = Theme.Text
        };
        openBtn.Click += (_, _) => OpenSettingsFolder();

        var resetBtn = new RoundedButton
        {
            Text = Loc.T("Сбросить настройки", "Reset settings"),
            Location = new Point(178, 80),
            Size = new Size(180, 34),
            FillColor = Theme.SurfaceLight,
            HoverColor = Theme.SurfaceHover,
            PressedColor = Theme.BorderLight,
            BorderColor = Theme.BorderLight,
            TextColor = Theme.Text
        };
        resetBtn.Click += (_, _) =>
        {
            var result = MessageBox.Show(
                FindForm(),
                Loc.T(
                    "Сбросить все прицелы и настройки к стандартным?\nТвои сохранённые профили будут заменены.",
                    "Reset all crosshairs and settings to defaults?\nYour saved profiles will be replaced."),
                Loc.T("Сброс настроек", "Reset settings"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (result == DialogResult.Yes) _owner.ResetSettings();
        };

        var exitBtn = new RoundedButton
        {
            Text = Loc.T("Выход из приложения", "Exit application"),
            Location = new Point(370, 80),
            Size = new Size(200, 34),
            FillColor = Theme.Surface,
            HoverColor = Theme.SurfaceHover,
            PressedColor = Theme.SurfaceLight,
            BorderColor = Theme.BorderLight,
            TextColor = Theme.Danger
        };
        exitBtn.Click += (_, _) => _owner.ExitApplication();

        var note = MakeLabel(
            Loc.T("Настройки сохраняются автоматически при каждом изменении.",
                  "Settings are saved automatically on every change."),
            Theme.FontSmall, Theme.TextDim, 16, 130, 768, 20);
        note.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        s2.Controls.Add(openBtn);
        s2.Controls.Add(resetBtn);
        s2.Controls.Add(exitBtn);
        s2.Controls.Add(note);
        AddSection(s2, ref y);

        // 4. О приложении
        var s3 = new SectionPanel(Loc.T("О приложении", "About"), 196)
        {
            Location = new Point(0, y),
            Width = 800
        };

        s3.Controls.Add(MakeLabel(
            Loc.T($"LiteCross · версия {AppInfo.DisplayVersion}", $"LiteCross · version {AppInfo.DisplayVersion}"),
            Theme.FontMedium, Theme.Text, 16, 42, 500, 22));
        var about = MakeLabel(
            Loc.T(
                "Лёгкий внешний прицел-оверлей для Windows. Работает поверх окон и не вмешивается в игру: без внедрения, хуков и чтения памяти.",
                "A lightweight external crosshair overlay for Windows. It works on top of windows and never interferes with the game: no injection, hooks or memory reading."),
            Theme.FontRegular, Theme.TextMuted, 16, 68, 768, 40);
        about.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        var disclaimer = MakeLabel(
            Loc.T(
                "Не является официальным продуктом Rob Run или Roblox. Ни одно стороннее приложение не может гарантировать отсутствие бана — используй осознанно и соблюдай правила игры.",
                "Not an official Rob Run or Roblox product. No third-party app can guarantee that a ban will not happen — use it responsibly and follow the game rules."),
            Theme.FontSmall, Theme.TextDim, 16, 118, 768, 48);
        disclaimer.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        s3.Controls.Add(about);
        s3.Controls.Add(disclaimer);
        AddSection(s3, ref y);

        UpdateLanguageButtons();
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

    private static RoundedButton MakeLanguageButton(string text)
    {
        return new RoundedButton
        {
            Text = text,
            Location = new Point(0, 41),
            Size = new Size(120, 32),
            FillColor = Theme.SurfaceLight,
            HoverColor = Theme.SurfaceHover,
            PressedColor = Theme.BorderLight,
            BorderColor = Theme.BorderLight,
            TextColor = Theme.Text,
            Font = Theme.FontRegular,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
    }

    private void SwitchLanguage(string language)
    {
        if (string.Equals(Loc.Normalize(language), Loc.Language, StringComparison.OrdinalIgnoreCase)) return;

        // Смена языка перестраивает всё окно, включая эту страницу, поэтому вызываем её
        // после завершения обработки клика, чтобы не уничтожать кнопку внутри её же события.
        BeginInvoke(new Action(() => _owner.SetLanguage(language)));
    }

    private void UpdateLanguageButtons()
    {
        bool ru = !Loc.IsEnglish;
        StyleLanguageButton(_langRu, ru);
        StyleLanguageButton(_langEn, !ru);
    }

    private static void StyleLanguageButton(RoundedButton button, bool active)
    {
        if (active)
        {
            button.FillColor = Theme.Accent;
            button.HoverColor = Theme.AccentHover;
            button.PressedColor = Theme.Accent;
            button.BorderColor = Theme.Accent;
            button.TextColor = Color.FromArgb(18, 18, 18);
            button.Font = Theme.FontMedium;
        }
        else
        {
            button.FillColor = Theme.Surface;
            button.HoverColor = Theme.SurfaceHover;
            button.PressedColor = Theme.SurfaceLight;
            button.BorderColor = Theme.BorderLight;
            button.TextColor = Theme.Text;
            button.Font = Theme.FontRegular;
        }

        button.Invalidate();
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

    private void OpenSettingsFolder()
    {
        try
        {
            Directory.CreateDirectory(SettingsStore.FolderPath);
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{SettingsStore.FolderPath}\"",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Diagnostics.LogError("SettingsPage.OpenSettingsFolder", ex);
            MessageBox.Show(
                FindForm(),
                Loc.T($"Не удалось открыть папку настроек:\n{SettingsStore.FolderPath}\n\n{ex.Message}",
                      $"Could not open the settings folder:\n{SettingsStore.FolderPath}\n\n{ex.Message}"),
                Loc.T("LiteCross — настройки", "LiteCross — settings"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    public void RefreshFromSettings()
    {
        _binding = true;
        _trayToggle.Checked = _owner.Settings.CloseToTray;
        _binding = false;
    }

    public void OnPageShown()
    {
        RefreshFromSettings();
    }
}
