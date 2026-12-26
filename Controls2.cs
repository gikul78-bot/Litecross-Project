using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;

namespace LiteCross;

public sealed class DarkTextBox : Control
{
    private readonly TextBox _box = new();
    private bool _focused;
    private string _placeholder = string.Empty;

    public bool ShowSearchIcon { get; set; }

    public string Placeholder
    {
        get => _placeholder;
        set
        {
            _placeholder = value ?? string.Empty;
#if NETFRAMEWORK
            ApplyCueBanner();
#else
            _box.PlaceholderText = _placeholder;
#endif
        }
    }

#if NETFRAMEWORK
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

    private void ApplyCueBanner()
    {
        if (!_box.IsHandleCreated) return;
        SendMessage(_box.Handle, 0x1501, (IntPtr)1, _placeholder);
    }
#endif

    [AllowNull]
    public override string Text
    {
        get => _box.Text;
        set => _box.Text = value ?? string.Empty;
    }

    public DarkTextBox()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 36;

        _box.BorderStyle = BorderStyle.None;
        _box.BackColor = Theme.Surface;
        _box.ForeColor = Theme.Text;
        _box.Font = Theme.FontRegular;
#if NETFRAMEWORK
        _box.HandleCreated += (_, _) => ApplyCueBanner();
#endif
        _box.GotFocus += (_, _) =>
        {
            _focused = true;
            Invalidate();
        };
        _box.LostFocus += (_, _) =>
        {
            _focused = false;
            Invalidate();
        };
        _box.TextChanged += (_, e) => OnTextChanged(e);
        Controls.Add(_box);
        Resize += (_, _) => LayoutBox();
        LayoutBox();
    }

    private void LayoutBox()
    {
        int left = ShowSearchIcon ? 36 : 12;
        int h = _box.PreferredHeight;
        _box.SetBounds(left, Math.Max(0, (Height - h) / 2), Math.Max(10, Width - left - 10), h);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Theme.RoundedRect(rect, 10f);
        using (var bg = new SolidBrush(Theme.Surface)) g.FillPath(bg, path);
        using (var pen = new Pen(_focused ? Theme.Accent : Theme.BorderLight, _focused ? 1.4f : 1f)) g.DrawPath(pen, path);

        if (ShowSearchIcon)
        {
            IconPainter.Draw(g, IconKind.Search, new RectangleF(11f, (Height - 18f) / 2f, 18f, 18f), Theme.TextMuted);
        }
    }
}

public sealed class SectionPanel : Panel
{
    public string Title { get; }

    public SectionPanel(string title, int height)
    {
        Title = title;
        Height = height;
        Width = 356;
        BackColor = Theme.Bg;
        Margin = new Padding(0, 0, 0, 12);
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Theme.RoundedRect(rect, 14f);
        using (var bg = new SolidBrush(Theme.Surface)) g.FillPath(bg, path);
        using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);

        TextRenderer.DrawText(
            g, Title, Theme.FontMedium,
            new Rectangle(16, 11, Width - 32, 22),
            Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

internal static class AuthorBadge
{
    /// <summary>Рисует плашку с ником автора в левом верхнем углу превью. Возвращает ширину плашки.</summary>
    public static float Draw(Graphics g, string? author, float x, float y, float maxWidth)
    {
        if (string.IsNullOrWhiteSpace(author) || maxWidth < 40f) return 0f;

        string text = author!.Trim();
        var textSize = TextRenderer.MeasureText(
            text, Theme.FontSmall, new Size(1000, 100),
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

        const float padLeft = 17f;
        const float padRight = 9f;
        const float h = 22f;
        // Небольшой запас: GDI может мерить строку чуть уже, чем реально рисует.
        const float slack = 12f;
        float w = Math.Min(maxWidth, padLeft + textSize.Width + padRight + slack);
        float textW = Math.Max(0f, w - padLeft - padRight + 4f);
        var rect = new RectangleF(x, y, w, h);

        using var path = Theme.RoundedRect(rect, 8f);
        using (var bg = new SolidBrush(Color.FromArgb(210, 10, 12, 16)))
        {
            g.FillPath(bg, path);
        }

        using (var border = new Pen(Color.FromArgb(90, 255, 138, 31), 1f))
        {
            g.DrawPath(border, path);
        }

        using (var dot = new SolidBrush(Theme.Accent))
        {
            g.FillEllipse(dot, x + 7f, y + h / 2f - 2.5f, 5f, 5f);
        }

        TextRenderer.DrawText(
            g, text, Theme.FontSmall,
            new Rectangle((int)(x + padLeft), (int)y, (int)textW, (int)h),
            Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        return w;
    }
}

public sealed class CrosshairPreview : Control
{
    public CrosshairProfile? Profile { get; set; }

    public CrosshairPreview()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Theme.Bg;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Theme.RoundedRect(rect, 16f);
        g.SetClip(path);

        using (var bg = new LinearGradientBrush(
            new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)),
            Color.FromArgb(28, 33, 44), Color.FromArgb(13, 16, 22), 90f))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        using (var grid = new Pen(Color.FromArgb(14, 255, 255, 255), 1f))
        {
            for (int x = 0; x < Width; x += 32) g.DrawLine(grid, x, 0, x, Height);
            for (int y = 0; y < Height; y += 32) g.DrawLine(grid, 0, y, Width, y);
        }

        float cx = Width / 2f;
        float cy = Height / 2f;
        using (var glowPath = new GraphicsPath())
        {
            glowPath.AddEllipse(cx - 95f, cy - 95f, 190f, 190f);
            using var glow = new PathGradientBrush(glowPath)
            {
                CenterColor = Color.FromArgb(24, 255, 138, 31),
                SurroundColors = new[] { Color.FromArgb(0, 255, 138, 31) }
            };
            g.FillPath(glow, glowPath);
        }

        g.ResetClip();

        if (Profile != null)
        {
            float ext = Math.Max(CrosshairRenderer.GetLogicalExtent(Profile), 8f);
            float zoom = Math.Clamp(Math.Min(Width, Height) * 0.16f / ext, 1.0f, 2.2f);
            CrosshairRenderer.Draw(g, Profile, cx, cy, zoom);
            AuthorBadge.Draw(g, Profile.Author, 12f, 12f, Width - 90f);

            string badge = $"×{zoom:0.0}";
            var bsz = TextRenderer.MeasureText(badge, Theme.FontSmall);
            float badgeW = bsz.Width + 14f;
            var badgeRect = new RectangleF(Width - badgeW - 12f, 12f, badgeW, 22f);
            using var bp = Theme.RoundedRect(badgeRect, 8f);
            using var bb = new SolidBrush(Color.FromArgb(150, 10, 12, 16));
            g.FillPath(bb, bp);
            TextRenderer.DrawText(g, badge, Theme.FontSmall, Rectangle.Round(badgeRect), Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        using (var border = new Pen(Theme.Border, 1f)) g.DrawPath(border, path);
    }
}

public sealed class CrosshairCard : Control
{
    private bool _hover;

    public int ProfileIndex { get; set; }
    public CrosshairProfile Profile { get; set; } = new();

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            Invalidate();
        }
    }

    private bool _selected;

    public event EventHandler? Activated;

    public CrosshairCard()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor | ControlStyles.StandardClick |
            ControlStyles.StandardDoubleClick, true);
        BackColor = Theme.Bg;
        Size = new Size(212, 164);
        Margin = new Padding(0, 0, 12, 12);
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var card = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var cardPath = Theme.RoundedRect(card, 14f);
        using (var bg = new SolidBrush(_hover ? Theme.SurfaceHover : Theme.Surface)) g.FillPath(bg, cardPath);
        using (var border = new Pen(_selected ? Theme.Accent : (_hover ? Theme.BorderLight : Theme.Border), _selected ? 2f : 1f))
        {
            g.DrawPath(border, cardPath);
        }

        var preview = new RectangleF(10f, 10f, Width - 20f, Height - 62f);
        using (var previewPath = Theme.RoundedRect(preview, 10f))
        {
            var oldClip = g.Clip;
            g.SetClip(previewPath, CombineMode.Intersect);
            using (var pbg = new LinearGradientBrush(
                new Rectangle((int)preview.X, (int)preview.Y, Math.Max(1, (int)preview.Width), Math.Max(1, (int)preview.Height)),
                Color.FromArgb(25, 29, 39), Color.FromArgb(12, 14, 19), 90f))
            {
                g.FillRectangle(pbg, preview);
            }

            using (var grid = new Pen(Color.FromArgb(11, 255, 255, 255), 1f))
            {
                for (float x = preview.X + 14f; x < preview.Right; x += 22f)
                    g.DrawLine(grid, x, preview.Top, x, preview.Bottom);
                for (float y = preview.Y + 14f; y < preview.Bottom; y += 22f)
                    g.DrawLine(grid, preview.Left, y, preview.Right, y);
            }

            // Карточки показывают прицел в реальном размере (1:1), как в галерее Crosshair X;
            // уменьшаем только совсем большие прицелы (например, Recoil), чтобы они влезли в превью.
            // Картинки и пиксель-арт не масштабируем, пока они целиком помещаются в превью.
            float ext = Math.Max(CrosshairRenderer.GetLogicalExtent(Profile), 8f);
            float zoom;
            if (Profile.Style is CrosshairStyle.Image or CrosshairStyle.Pixel)
            {
                zoom = Math.Min(1f, Math.Min(preview.Width, preview.Height) * 0.5f / Math.Max(1f, ext - 2f));
            }
            else
            {
                zoom = Math.Min(1f, Math.Min(preview.Width, preview.Height) * 0.92f / (ext * 2f));
            }

            zoom = Math.Max(zoom, 0.35f);
            CrosshairRenderer.Draw(g, Profile, preview.X + preview.Width / 2f, preview.Y + preview.Height / 2f, zoom);
            AuthorBadge.Draw(g, Profile.Author, preview.X + 8f, preview.Y + 8f, preview.Width - 16f);
            g.Clip = oldClip;
        }

        using (var border = new Pen(Color.FromArgb(26, 255, 255, 255), 1f)) g.DrawPath(border, Theme.RoundedRect(preview, 10f));

        var nameRect = new Rectangle(14, Height - 44, Width - 28, 22);
        TextRenderer.DrawText(g, Profile.Name, Theme.FontMedium, nameRect, Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        using (var dot = new SolidBrush(Theme.ParseColor(Profile.ColorHex, Theme.Green)))
        {
            g.FillEllipse(dot, 15f, Height - 18f, 8f, 8f);
        }

        var styleRect = new Rectangle(29, Height - 25, Width - 39, 18);
        string subtitle = $"{GameCatalog.Of(Profile)} · {Profile.Style.DisplayName()}";
        if (!string.IsNullOrEmpty(Profile.Author)) subtitle += " · по мотивам";
        TextRenderer.DrawText(g, subtitle, Theme.FontSmall, styleRect, Theme.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        Activated?.Invoke(this, EventArgs.Empty);
        base.OnMouseDoubleClick(e);
    }
}

/// <summary>Чип игрового раздела в галерее: цветная точка, название игры и число прицелов в разделе.</summary>
public sealed class GameChip : Control
{
    private const int PadX = 13;
    private const int DotSize = 7;
    private const int DotGap = 7;
    private const int CountGap = 8;

    private static readonly TextFormatFlags TextFlags =
        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
        TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    private bool _hover;
    private bool _selected;

    public string Title { get; set; } = string.Empty;
    public int Count { get; set; }
    public Color DotColor { get; set; } = Theme.TextMuted;
    public bool ShowDot { get; set; } = true;

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            Invalidate();
        }
    }

    public GameChip()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor | ControlStyles.StandardClick |
            ControlStyles.Selectable, true);
        BackColor = Theme.Bg;
        Height = 34;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    private int LeftPad => ShowDot ? PadX + DotSize + DotGap : PadX;

    public int PreferredWidth()
    {
        int titleW = TextRenderer.MeasureText(Title, Theme.FontMedium, new Size(1000, 100), TextFlags).Width;
        int countW = TextRenderer.MeasureText(CountText, Theme.FontSmall, new Size(1000, 100), TextFlags).Width;
        return LeftPad + titleW + CountGap + countW + PadX + 4;
    }

    private string CountText => Count.ToString();

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Theme.RoundedRect(rect, 10f);
        Color fill = _selected ? Theme.Accent : (_hover ? Theme.SurfaceHover : Theme.Surface);
        using (var bg = new SolidBrush(fill)) g.FillPath(bg, path);
        Color border = _selected ? Theme.Accent : (_hover ? Theme.BorderLight : Theme.Border);
        using (var pen = new Pen(border, 1f)) g.DrawPath(pen, path);

        int titleW = TextRenderer.MeasureText(Title, Theme.FontMedium, new Size(1000, 100), TextFlags).Width;
        string countText = CountText;
        int countW = TextRenderer.MeasureText(countText, Theme.FontSmall, new Size(1000, 100), TextFlags).Width;
        int total = LeftPad + titleW + CountGap + countW + PadX;
        int x = Math.Max(PadX, (Width - total) / 2);
        int contentX = x;

        if (ShowDot)
        {
            using var dot = new SolidBrush(_selected ? Color.FromArgb(32, 22, 10) : DotColor);
            g.FillEllipse(dot, contentX, (Height - DotSize) / 2f, DotSize, DotSize);
            contentX += DotSize + DotGap;
        }

        Color titleColor = _selected ? Color.FromArgb(24, 18, 10) : Theme.Text;
        Color countColor = _selected ? Color.FromArgb(112, 68, 22) : Theme.TextDim;
        TextRenderer.DrawText(g, Title, Theme.FontMedium, new Rectangle(contentX, 0, titleW + 6, Height), titleColor, TextFlags);
        TextRenderer.DrawText(g, countText, Theme.FontSmall, new Rectangle(contentX + titleW + CountGap, 0, countW + 6, Height), countColor, TextFlags);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }
}

public sealed class HeroPanel : Control
{
    public HeroPanel()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Theme.Bg;
        Height = 128;
        Dock = DockStyle.Fill;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Theme.RoundedRect(rect, 16f);
        var oldClip = g.Clip;
        g.SetClip(path, CombineMode.Intersect);

        using (var bg = new LinearGradientBrush(
            new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)),
            Color.FromArgb(31, 38, 52), Color.FromArgb(17, 20, 27), 0f))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        using (var glowPath = new GraphicsPath())
        {
            glowPath.AddEllipse(Width - 300f, -120f, 380f, 380f);
            using var glow = new PathGradientBrush(glowPath)
            {
                CenterColor = Color.FromArgb(46, 255, 138, 31),
                SurroundColors = new[] { Color.FromArgb(0, 255, 138, 31) }
            };
            g.FillPath(glow, glowPath);
        }

        g.ResetClip();

        TextRenderer.DrawText(g, "Прицел под твой стиль", Theme.FontHero,
            new Rectangle(26, 18, Math.Max(100, Width - 360), 34), Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, "Прицелы для Rust, Fortnite и Rob Run: выбери раздел или настрой свой в редакторе.", Theme.FontRegular,
            new Rectangle(28, 53, Math.Max(100, Width - 360), 22), Theme.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

        if (Width >= 760)
        {
            var samples = new[]
            {
                (new CrosshairProfile { Style = CrosshairStyle.Circle, ColorHex = "#22E6FF", Thickness = 2, Length = 11, Gap = 0, OutlineThickness = 1 }, 1.35f),
                (new CrosshairProfile { Style = CrosshairStyle.Cross, ColorHex = "#3DFF8B", Thickness = 2, Length = 8, Gap = 4, OutlineThickness = 1 }, 1.35f),
                (new CrosshairProfile { Style = CrosshairStyle.X, ColorHex = "#FF4FD8", Thickness = 2, Length = 7, Gap = 4, OutlineThickness = 1 }, 1.25f),
                (new CrosshairProfile { Style = CrosshairStyle.Dot, ColorHex = "#FFFFFF", Thickness = 2, DotSize = 6, OutlineThickness = 1 }, 1.4f)
            };

            float baseX = Width - 220f;
            for (int i = 0; i < samples.Length; i++)
            {
                float px = baseX + (i % 2) * 84f + 28f;
                float py = 34f + (i / 2) * 50f + 16f;
                using (var halo = new SolidBrush(Color.FromArgb(22, 255, 255, 255)))
                {
                    g.FillEllipse(halo, px - 24f, py - 24f, 48f, 48f);
                }

                CrosshairRenderer.Draw(g, samples[i].Item1, px, py, samples[i].Item2);
            }
        }

        using (var border = new Pen(Theme.Border, 1f)) g.DrawPath(border, path);
        g.Clip = oldClip;
    }
}

public sealed class NavButton : Control
{
    private bool _hover;
    private bool _selected;

    public IconKind Icon { get; set; } = IconKind.Crosshair;

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            Invalidate();
        }
    }

    public NavButton()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor | ControlStyles.StandardClick, true);
        BackColor = Theme.SidebarBg;
        Height = 42;
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        if (_selected || _hover)
        {
            using var path = Theme.RoundedRect(rect, 10f);
            using var bg = new SolidBrush(_selected ? Color.FromArgb(27, 32, 43) : Color.FromArgb(19, 23, 31));
            g.FillPath(bg, path);
        }

        if (_selected)
        {
            using var barPath = Theme.RoundedRect(new RectangleF(0f, 10f, 3f, Height - 20f), 1.5f);
            using var bar = new SolidBrush(Theme.Accent);
            g.FillPath(bar, barPath);
        }

        Color iconColor = _selected ? Theme.Accent : (_hover ? Theme.Text : Theme.TextMuted);
        IconPainter.Draw(g, Icon, new RectangleF(16f, (Height - 20f) / 2f, 20f, 20f), iconColor);

        TextRenderer.DrawText(g, Text, _selected ? Theme.FontMedium : Theme.FontRegular,
            new Rectangle(46, 0, Width - 52, Height),
            _selected ? Theme.Text : (_hover ? Theme.Text : Theme.TextMuted),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }
}

public sealed class SidebarPanel : Panel
{
    public SidebarPanel()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.SidebarBg;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        IconPainter.Draw(g, IconKind.Crosshair, new RectangleF(22f, 19f, 27f, 27f), Theme.Accent);

        string first = "Lite";
        string second = "Cross";
        var s1 = TextRenderer.MeasureText(g, first, Theme.FontLogo, Size.Empty, TextFormatFlags.NoPadding);
        var s2 = TextRenderer.MeasureText(g, second, Theme.FontLogo, Size.Empty, TextFormatFlags.NoPadding);
        int total = s1.Width + s2.Width;
        int startX = 56;
        if (startX + total > Width - 10)
        {
            startX = Math.Max(54, Width - total - 10);
        }

        TextRenderer.DrawText(g, first, Theme.FontLogo, new Rectangle(startX, 0, s1.Width + 4, 64), Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, second, Theme.FontLogo, new Rectangle(startX + s1.Width, 0, s2.Width + 4, 64), Theme.Accent,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        using var line = new Pen(Theme.Border, 1f);
        g.DrawLine(line, Width - 1, 0, Width - 1, Height);
    }
}
