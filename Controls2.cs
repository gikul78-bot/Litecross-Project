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
        using var path = Theme.RoundedRect(rect, 6f);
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
        using var path = Theme.RoundedRect(rect, 8f);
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

        const float padX = 8f;
        const float h = 20f;
        // Небольшой запас: GDI может мерить строку чуть уже, чем реально рисует.
        const float slack = 12f;
        float w = Math.Min(maxWidth, padX * 2f + textSize.Width + slack);
        float textW = Math.Max(0f, w - padX * 2f + 4f);
        var rect = new RectangleF(x, y, w, h);

        using var path = Theme.RoundedRect(rect, 4f);
        using (var bg = new SolidBrush(Color.FromArgb(190, 18, 18, 18)))
        {
            g.FillPath(bg, path);
        }

        TextRenderer.DrawText(
            g, text, Theme.FontSmall,
            new Rectangle((int)(x + padX), (int)y, (int)textW, (int)h),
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
        using var path = Theme.RoundedRect(rect, 8f);
        var oldClip = g.Clip;
        g.SetClip(path, CombineMode.Intersect);
        using (var bg = new SolidBrush(Theme.PreviewBg))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        g.Clip = oldClip;

        if (Profile != null)
        {
            float ext = Math.Max(CrosshairRenderer.GetLogicalExtent(Profile), 8f);
            float zoom = Math.Clamp(Math.Min(Width, Height) * 0.16f / ext, 1.0f, 2.2f);
            CrosshairRenderer.Draw(g, Profile, Width / 2f, Height / 2f, zoom);
            AuthorBadge.Draw(g, Profile.Author, 12f, 12f, Width - 24f);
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
        using var cardPath = Theme.RoundedRect(card, 8f);
        using (var bg = new SolidBrush(_hover ? Theme.SurfaceHover : Theme.Surface)) g.FillPath(bg, cardPath);
        using (var border = new Pen(_selected ? Theme.Accent : (_hover ? Theme.BorderLight : Theme.Border), _selected ? 1.6f : 1f))
        {
            g.DrawPath(border, cardPath);
        }

        var preview = new RectangleF(10f, 10f, Width - 20f, Height - 62f);
        using (var previewPath = Theme.RoundedRect(preview, 6f))
        {
            var oldClip = g.Clip;
            g.SetClip(previewPath, CombineMode.Intersect);
            using (var pbg = new SolidBrush(Theme.PreviewBg))
            {
                g.FillRectangle(pbg, preview);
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

        using (var previewPath = Theme.RoundedRect(preview, 6f))
        using (var previewBorder = new Pen(Theme.Border, 1f))
        {
            g.DrawPath(previewBorder, previewPath);
        }

        var nameRect = new Rectangle(14, Height - 44, Width - 28, 22);
        TextRenderer.DrawText(g, Loc.ProfileName(Profile.Name), Theme.FontMedium, nameRect, Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        using (var dot = new SolidBrush(Theme.ParseColor(Profile.ColorHex, Theme.Green)))
        {
            g.FillEllipse(dot, 15f, Height - 18f, 8f, 8f);
        }

        var styleRect = new Rectangle(29, Height - 25, Width - 39, 18);
        string subtitle = $"{GameCatalog.DisplayName(Profile.Game)} · {Profile.Style.DisplayName()}";
        if (!string.IsNullOrEmpty(Profile.Author)) subtitle += Loc.T(" · по мотивам", " · inspired by");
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

/// <summary>Карточка схемы курсоров в разделе «Курсоры»: превью указателя, название и подпись.</summary>
public sealed class CursorCard : Control
{
    private bool _hover;
    private bool _selected;

    public CursorScheme? Scheme { get; set; }
    public string[] PreviewPaths { get; set; } = Array.Empty<string>();
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;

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

    public CursorCard()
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
        using (var cardPath = Theme.RoundedRect(card, 8f))
        {
            using (var bg = new SolidBrush(_hover ? Theme.SurfaceHover : Theme.Surface)) g.FillPath(bg, cardPath);
            using var border = new Pen(_selected ? Theme.Accent : (_hover ? Theme.BorderLight : Theme.Border), _selected ? 1.6f : 1f);
            g.DrawPath(border, cardPath);
        }

        var preview = new RectangleF(10f, 10f, Width - 20f, Height - 62f);
        using (var previewPath = Theme.RoundedRect(preview, 6f))
        {
            var oldClip = g.Clip;
            g.SetClip(previewPath, CombineMode.Intersect);
            using (var pbg = new SolidBrush(Theme.PreviewBg)) g.FillRectangle(pbg, preview);

            DrawPreviewGrid(g, preview);

            g.Clip = oldClip;
        }

        using (var previewPath = Theme.RoundedRect(preview, 6f))
        using (var previewBorder = new Pen(Theme.Border, 1f))
        {
            g.DrawPath(previewBorder, previewPath);
        }

        var titleRect = new Rectangle(14, Height - 44, Width - 28, 22);
        TextRenderer.DrawText(g, Title, Theme.FontMedium, titleRect, Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        int subtitleWidth = Width - 28;
        if (_selected)
        {
            string badge = Loc.T("Активен", "Active");
            const TextFormatFlags measureFlags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            int textW = TextRenderer.MeasureText(g, badge, Theme.FontTiny, new Size(200, 40), measureFlags).Width;
            int pillW = textW + 14;
            var pill = new RectangleF(Width - 14f - pillW, Height - 25f, pillW, 18f);
            using (var pillPath = Theme.RoundedRect(pill, 9f))
            using (var pillBg = new SolidBrush(Theme.Accent))
            {
                g.FillPath(pillBg, pillPath);
            }

            TextRenderer.DrawText(g, badge, Theme.FontTiny,
                new Rectangle((int)pill.X, (int)pill.Y, pillW, 18),
                Color.FromArgb(18, 18, 18),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            subtitleWidth = Math.Max(30, (int)pill.X - 20);
        }

        var subRect = new Rectangle(14, Height - 24, subtitleWidth, 18);
        TextRenderer.DrawText(g, Subtitle, Theme.FontSmall, subRect, Theme.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    // Превью пака: все виды курсоров из набора сеткой, как в «Демонстрации» пака.
    private void DrawPreviewGrid(Graphics g, RectangleF preview)
    {
        var paths = PreviewPaths;
        if (paths == null || paths.Length == 0) return;

        const int cols = 6;
        const int cell = 30;
        const int icon = 22;
        int rows = (paths.Length + cols - 1) / cols;
        float top = preview.Y + (preview.Height - rows * cell) / 2f;

        for (int row = 0; row < rows; row++)
        {
            int inRow = Math.Min(cols, paths.Length - row * cols);
            float left = preview.X + (preview.Width - inRow * cell) / 2f + (cell - icon) / 2f;
            float y = top + row * cell + (cell - icon) / 2f;
            for (int col = 0; col < inRow; col++)
            {
                CursorPreview.DrawIcon(g, paths[row * cols + col], left + col * cell, y, icon);
            }
        }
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

        // Спокойные вкладки-разделы: без цветных пилюль, выбранный раздел
        // подчёркивается акцентной линией, как в навигации Windows 11.
        if (_hover && !_selected)
        {
            var hoverRect = new RectangleF(0.5f, 3f, Width - 1f, Height - 8f);
            using var hoverPath = Theme.RoundedRect(hoverRect, 6f);
            using var hoverBg = new SolidBrush(Color.FromArgb(16, 255, 255, 255));
            g.FillPath(hoverBg, hoverPath);
        }

        int titleW = TextRenderer.MeasureText(Title, Theme.FontMedium, new Size(1000, 100), TextFlags).Width;
        string countText = CountText;
        int countW = TextRenderer.MeasureText(countText, Theme.FontSmall, new Size(1000, 100), TextFlags).Width;
        int total = LeftPad + titleW + CountGap + countW + PadX;
        int x = Math.Max(PadX, (Width - total) / 2);
        int contentX = x;

        if (ShowDot)
        {
            using var dot = new SolidBrush(_selected ? DotColor : Theme.Blend(DotColor, Theme.Bg, 0.35f));
            g.FillEllipse(dot, contentX, (Height - 3f - DotSize) / 2f, DotSize, DotSize);
            contentX += DotSize + DotGap;
        }

        TextRenderer.DrawText(g, Title, Theme.FontMedium, new Rectangle(contentX, 0, titleW + 6, Height - 2),
            _selected || _hover ? Theme.Text : Theme.TextMuted, TextFlags);
        TextRenderer.DrawText(g, countText, Theme.FontSmall, new Rectangle(contentX + titleW + CountGap, 0, countW + 6, Height - 2),
            Theme.TextDim, TextFlags);

        if (_selected)
        {
            using var bar = new SolidBrush(Theme.Accent);
            g.FillRectangle(bar, 1f, Height - 3f, Width - 2f, 2f);
        }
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

public sealed class NavButton : Control
{
    private bool _hover;
    private bool _selected;
    private string? _badge;

    public IconKind Icon { get; set; } = IconKind.Crosshair;

    /// <summary>Небольшой бейдж справа в кнопке (например, «Новое»).</summary>
    public string? Badge
    {
        get => _badge;
        set
        {
            if (string.Equals(_badge, value, StringComparison.Ordinal)) return;
            _badge = value;
            Invalidate();
        }
    }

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

        var rect = new RectangleF(2f, 2f, Width - 4f, Height - 4f);
        if (_selected || _hover)
        {
            using var path = Theme.RoundedRect(rect, 6f);
            using var bg = new SolidBrush(_selected ? Color.FromArgb(46, 46, 46) : Color.FromArgb(38, 38, 38));
            g.FillPath(bg, path);
        }

        if (_selected)
        {
            using var barPath = Theme.RoundedRect(new RectangleF(0f, 11f, 3f, Height - 22f), 1.5f);
            using var bar = new SolidBrush(Theme.Accent);
            g.FillPath(bar, barPath);
        }

        Color iconColor = _selected || _hover ? Theme.Text : Theme.TextMuted;
        IconPainter.Draw(g, Icon, new RectangleF(16f, (Height - 20f) / 2f, 20f, 20f), iconColor);

        TextRenderer.DrawText(g, Text, _selected ? Theme.FontMedium : Theme.FontRegular,
            new Rectangle(46, 0, Width - 52, Height),
            _selected || _hover ? Theme.Text : Theme.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        if (!string.IsNullOrEmpty(_badge))
        {
            const TextFormatFlags measureFlags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            Size textSize = TextRenderer.MeasureText(g, _badge!, Theme.FontTiny, new Size(200, 40), measureFlags);
            int badgeW = textSize.Width + 14;
            const int badgeH = 19;
            float badgeX = Width - badgeW - 10f;
            float badgeY = (Height - badgeH) / 2f;
            var badgeRect = new RectangleF(badgeX, badgeY, badgeW, badgeH);
            using (var badgePath = Theme.RoundedRect(badgeRect, badgeH / 2f))
            using (var badgeBg = new SolidBrush(Theme.Accent))
            {
                g.FillPath(badgeBg, badgePath);
            }

            TextRenderer.DrawText(g, _badge!, Theme.FontTiny,
                new Rectangle((int)badgeX, (int)badgeY, badgeW, badgeH),
                Color.FromArgb(18, 18, 18),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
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

        IconPainter.Draw(g, IconKind.Crosshair, new RectangleF(22f, 19f, 26f, 26f), Theme.Accent);

        TextRenderer.DrawText(g, "LiteCross", Theme.FontLogo,
            new Rectangle(56, 0, Math.Max(10, Width - 64), 64), Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

        using var line = new Pen(Theme.Border, 1f);
        g.DrawLine(line, Width - 1, 0, Width - 1, Height);
    }
}
