using System.Diagnostics;

namespace LiteCross;

public sealed class SettingsPage : UserControl
{
    private readonly MainForm _owner;
    private readonly ToggleSwitch _trayToggle;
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
            Text = "Настройки",
            Font = Theme.FontTitle,
            ForeColor = Theme.Text,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(24, 20)
        };
        var subtitle = new Label
        {
            Text = "Поведение, файлы настроек и информация о программе.",
            Font = Theme.FontRegular,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(25, 56)
        };
        Controls.Add(title);
        Controls.Add(subtitle);

        int y = 92;

        // 1. Поведение
        var s1 = new SectionPanel("Поведение", 132)
        {
            Location = new Point(0, y),
            Width = 800
        };

        s1.Controls.Add(MakeLabel("Закрывать окно в трей", Theme.FontRegular, Theme.Text, 16, 46, 300, 24));
        var desc = MakeLabel("Прицел продолжит работать, пока приложение находится в трее.", Theme.FontSmall, Theme.TextMuted, 16, 72, 700, 20);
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

        // 2. Данные
        var s2 = new SectionPanel("Настройки и данные", 178)
        {
            Location = new Point(0, y),
            Width = 800
        };

        var pathLabel = MakeLabel($"Файл настроек: {SettingsStore.FilePath}", Theme.FontSmall, Theme.TextMuted, 16, 44, 768, 22);
        pathLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        s2.Controls.Add(pathLabel);

        var openBtn = new RoundedButton
        {
            Text = "Открыть папку",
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
            Text = "Сбросить настройки",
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
                "Сбросить все прицелы и настройки к стандартным?\nТвои сохранённые профили будут заменены.",
                "Сброс настроек",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (result == DialogResult.Yes) _owner.ResetSettings();
        };

        var exitBtn = new RoundedButton
        {
            Text = "Выход из приложения",
            Location = new Point(370, 80),
            Size = new Size(200, 34),
            FillColor = Theme.Surface,
            HoverColor = Theme.SurfaceHover,
            PressedColor = Theme.SurfaceLight,
            BorderColor = Theme.BorderLight,
            TextColor = Theme.Danger
        };
        exitBtn.Click += (_, _) => _owner.ExitApplication();

        var note = MakeLabel("Настройки сохраняются автоматически при каждом изменении.", Theme.FontSmall, Theme.TextDim, 16, 130, 768, 20);
        note.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        s2.Controls.Add(openBtn);
        s2.Controls.Add(resetBtn);
        s2.Controls.Add(exitBtn);
        s2.Controls.Add(note);
        AddSection(s2, ref y);

        // 3. О приложении
        var s3 = new SectionPanel("О приложении", 196)
        {
            Location = new Point(0, y),
            Width = 800
        };

        s3.Controls.Add(MakeLabel($"LiteCross · версия {AppInfo.DisplayVersion}", Theme.FontMedium, Theme.Text, 16, 42, 500, 22));
        var about = MakeLabel(
            "Лёгкий внешний прицел-оверлей для Windows. Работает поверх окон и не вмешивается в игру: без внедрения, хуков и чтения памяти.",
            Theme.FontRegular, Theme.TextMuted, 16, 68, 768, 40);
        about.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        var disclaimer = MakeLabel(
            "Не является официальным продуктом Rob Run или Roblox. Ни одно стороннее приложение не может гарантировать отсутствие бана — используй осознанно и соблюдай правила игры.",
            Theme.FontSmall, Theme.TextDim, 16, 118, 768, 48);
        disclaimer.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        s3.Controls.Add(about);
        s3.Controls.Add(disclaimer);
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
                $"Не удалось открыть папку настроек:\n{SettingsStore.FolderPath}\n\n{ex.Message}",
                "LiteCross — настройки",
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
