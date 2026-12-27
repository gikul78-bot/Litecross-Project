using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace LiteCross;

public enum IconKind
{
    Crosshair,
    Editor,
    Keyboard,
    Settings,
    Info,
    Search,
    Cursor
}

public static class IconPainter
{
    public static void Draw(Graphics g, IconKind kind, RectangleF r, Color color)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using var pen = new Pen(color, 1.8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        float cx = r.X + r.Width / 2f;
        float cy = r.Y + r.Height / 2f;
        float s = Math.Min(r.Width, r.Height);

        switch (kind)
        {
            case IconKind.Crosshair:
            {
                float rad = s * 0.28f;
                g.DrawEllipse(pen, cx - rad, cy - rad, rad * 2f, rad * 2f);
                float inner = rad * 0.5f;
                float outer = s * 0.48f;
                g.DrawLine(pen, cx - outer, cy, cx - inner, cy);
                g.DrawLine(pen, cx + inner, cy, cx + outer, cy);
                g.DrawLine(pen, cx, cy - outer, cx, cy - inner);
                g.DrawLine(pen, cx, cy + inner, cx, cy + outer);
                break;
            }
            case IconKind.Editor:
            {
                var p1 = new PointF(r.X + s * 0.24f, r.Y + s * 0.76f);
                var p2 = new PointF(r.X + s * 0.74f, r.Y + s * 0.26f);
                g.DrawLine(pen, p1, p2);
                var tip = new PointF(r.X + s * 0.14f, r.Y + s * 0.86f);
                var b1 = new PointF(r.X + s * 0.25f, r.Y + s * 0.61f);
                var b2 = new PointF(r.X + s * 0.39f, r.Y + s * 0.75f);
                g.DrawPolygon(pen, new[] { tip, b1, b2 });
                g.DrawLine(pen, r.X + s * 0.62f, r.Y + s * 0.22f, r.X + s * 0.78f, r.Y + s * 0.38f);
                break;
            }
            case IconKind.Keyboard:
            {
                var rect = new RectangleF(r.X + s * 0.1f, r.Y + s * 0.26f, s * 0.8f, s * 0.48f);
                using (var path = Theme.RoundedRect(rect, s * 0.1f)) g.DrawPath(pen, path);
                for (int i = 0; i < 4; i++)
                {
                    float kx = rect.X + rect.Width * (0.18f + i * 0.21f);
                    g.DrawLine(pen, kx, rect.Y + rect.Height * 0.34f, kx + s * 0.05f, rect.Y + rect.Height * 0.34f);
                }

                g.DrawLine(pen, rect.X + rect.Width * 0.3f, rect.Y + rect.Height * 0.68f,
                    rect.X + rect.Width * 0.7f, rect.Y + rect.Height * 0.68f);
                break;
            }
            case IconKind.Settings:
            {
                for (int i = 0; i < 3; i++)
                {
                    float y = r.Y + s * (0.25f + i * 0.25f);
                    g.DrawLine(pen, r.X + s * 0.12f, y, r.X + s * 0.88f, y);
                    float kx = r.X + s * (i == 0 ? 0.35f : i == 1 ? 0.68f : 0.48f);
                    using var brush = new SolidBrush(Theme.SidebarBg);
                    g.FillEllipse(brush, kx - s * 0.1f, y - s * 0.1f, s * 0.2f, s * 0.2f);
                    g.DrawEllipse(pen, kx - s * 0.1f, y - s * 0.1f, s * 0.2f, s * 0.2f);
                }

                break;
            }
            case IconKind.Info:
            {
                g.DrawEllipse(pen, cx - s * 0.4f, cy - s * 0.4f, s * 0.8f, s * 0.8f);
                g.DrawLine(pen, cx, cy - s * 0.02f, cx, cy + s * 0.22f);
                using var b = new SolidBrush(color);
                g.FillEllipse(b, cx - s * 0.055f, cy - s * 0.25f, s * 0.11f, s * 0.11f);
                break;
            }
            case IconKind.Search:
            {
                float sr = s * 0.27f;
                g.DrawEllipse(pen, cx - sr - s * 0.08f, cy - sr - s * 0.08f, sr * 2f, sr * 2f);
                g.DrawLine(pen, cx + sr * 0.6f, cy + sr * 0.6f, r.X + s * 0.86f, r.Y + s * 0.86f);
                break;
            }
            case IconKind.Cursor:
            {
                // Контур классической стрелки курсора.
                var arrow = new[]
                {
                    new PointF(r.X + s * 0.26f, r.Y + s * 0.10f),
                    new PointF(r.X + s * 0.26f, r.Y + s * 0.80f),
                    new PointF(r.X + s * 0.43f, r.Y + s * 0.63f),
                    new PointF(r.X + s * 0.56f, r.Y + s * 0.92f),
                    new PointF(r.X + s * 0.69f, r.Y + s * 0.86f),
                    new PointF(r.X + s * 0.56f, r.Y + s * 0.57f),
                    new PointF(r.X + s * 0.80f, r.Y + s * 0.57f)
                };
                g.DrawPolygon(pen, arrow);
                break;
            }
        }

        g.Restore(state);
    }
}

public sealed class RoundedButton : Control
{
    private bool _hover;
    private bool _down;

    public int CornerRadius { get; set; } = 6;
    public Color FillColor { get; set; } = Theme.SurfaceLight;
    public Color HoverColor { get; set; } = Theme.SurfaceHover;
    public Color PressedColor { get; set; } = Theme.BorderLight;
    public Color BorderColor { get; set; } = Color.Transparent;
    public Color TextColor { get; set; } = Theme.Text;
    public float BorderWidth { get; set; } = 1f;

    public RoundedButton()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor | ControlStyles.StandardClick |
            ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Font = Theme.FontMedium;
        TabStop = true;
        Size = new Size(120, 34);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Color fill = !Enabled ? Theme.Blend(FillColor, Theme.Bg, 0.55f)
            : _down ? PressedColor
            : _hover ? HoverColor
            : FillColor;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Theme.RoundedRect(rect, CornerRadius);
        using (var b = new SolidBrush(fill)) g.FillPath(b, path);

        if (BorderColor.A > 0 && BorderWidth > 0)
        {
            using var pen = new Pen(BorderColor, BorderWidth);
            g.DrawPath(pen, path);
        }

        if (Focused)
        {
            using var focusPen = new Pen(Theme.Accent, 1.5f);
            g.DrawPath(focusPen, path);
        }

        Color textColor = Enabled ? TextColor : Theme.TextDim;
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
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
        _down = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _down = true;
            Invalidate();
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _down = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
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

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }
}

public enum WindowButtonKind
{
    Minimize,
    Maximize,
    Close
}

public sealed class WindowButton : Control
{
    private bool _hover;

    public WindowButtonKind Kind { get; set; } = WindowButtonKind.Close;
    public bool IsRestore { get; set; }

    public WindowButton()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.StandardClick, true);
        BackColor = Theme.TopBarBg;
        Cursor = Cursors.Hand;
        Size = new Size(46, 56);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_hover)
        {
            using var bg = new SolidBrush(Kind == WindowButtonKind.Close
                ? Color.FromArgb(196, 43, 28)
                : Theme.SurfaceLight);
            g.FillRectangle(bg, ClientRectangle);
        }

        Color color = _hover
            ? (Kind == WindowButtonKind.Close ? Color.White : Theme.Text)
            : Theme.TextMuted;

        float cx = Width / 2f;
        float cy = Height / 2f;
        using var pen = new Pen(color, 1.4f);

        switch (Kind)
        {
            case WindowButtonKind.Minimize:
                g.DrawLine(pen, cx - 5f, cy, cx + 5f, cy);
                break;
            case WindowButtonKind.Maximize:
                if (IsRestore)
                {
                    g.DrawRectangle(pen, cx - 4f, cy - 2.5f, 7f, 6.5f);
                    g.DrawLines(pen, new[]
                    {
                        new PointF(cx - 2.5f, cy - 4.5f),
                        new PointF(cx + 4.5f, cy - 4.5f),
                        new PointF(cx + 4.5f, cy + 2.5f)
                    });
                }
                else
                {
                    g.DrawRectangle(pen, cx - 5f, cy - 5f, 10f, 10f);
                }

                break;
            case WindowButtonKind.Close:
                g.DrawLine(pen, cx - 4.5f, cy - 4.5f, cx + 4.5f, cy + 4.5f);
                g.DrawLine(pen, cx + 4.5f, cy - 4.5f, cx - 4.5f, cy + 4.5f);
                break;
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

public sealed class ToggleSwitch : Control
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    private readonly Stopwatch _watch = new();
    private bool _checked;
    private float _pos;
    private float _startPos;

    public event EventHandler? CheckedChanged;

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            _startPos = _pos;
            _watch.Restart();
            _timer.Start();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ToggleSwitch()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable |
            ControlStyles.StandardClick, true);
        BackColor = Color.Transparent;
        Size = new Size(52, 28);
        Cursor = Cursors.Hand;
        TabStop = true;
        _timer.Tick += (_, _) =>
        {
            float t = Math.Min(1f, _watch.ElapsedMilliseconds / 140f);
            float target = _checked ? 1f : 0f;
            float eased = 1f - (float)Math.Pow(1f - t, 3);
            _pos = _startPos + (target - _startPos) * eased;
            if (t >= 1f)
            {
                _pos = target;
                _timer.Stop();
            }

            Invalidate();
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var track = new RectangleF(0f, 3f, Width, Height - 6f);
        Color off = Color.FromArgb(78, 78, 78);
        Color on = Theme.Accent;
        Color trackColor = Theme.Blend(off, on, _pos);

        using (var path = Theme.RoundedRect(track, track.Height / 2f))
        using (var brush = new SolidBrush(trackColor))
        {
            g.FillPath(brush, path);
        }

        float radius = Height / 2f - 3.5f;
        float minX = 3.5f + radius;
        float maxX = Width - 3.5f - radius;
        float thumbX = minX + (maxX - minX) * _pos;
        float thumbY = Height / 2f;

        using (var shadow = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
        {
            g.FillEllipse(shadow, thumbX - radius, thumbY - radius + 1f, radius * 2f, radius * 2f);
        }

        using (var thumb = new SolidBrush(Color.White))
        {
            g.FillEllipse(thumb, thumbX - radius, thumbY - radius, radius * 2f, radius * 2f);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        Checked = !Checked;
        base.OnClick(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space)
        {
            Checked = !Checked;
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }
}

public sealed class CustomSlider : Control
{
    private int _value;
    private bool _dragging;

    public int Minimum { get; set; }
    public int Maximum { get; set; } = 100;
    public event EventHandler? ValueChanged;

    public int Value
    {
        get => _value;
        set
        {
            int v = Math.Clamp(value, Minimum, Maximum);
            if (_value == v) return;
            _value = v;
            ValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    public CustomSlider()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Height = 28;
        TabStop = true;
    }

    private const float Pad = 9f;

    private float ThumbX
    {
        get
        {
            float usable = Math.Max(1f, Width - Pad * 2f);
            float ratio = Maximum > Minimum ? (float)(_value - Minimum) / (Maximum - Minimum) : 0f;
            return Pad + usable * Math.Clamp(ratio, 0f, 1f);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float cy = Height / 2f;
        float left = Pad;
        float right = Math.Max(left + 1f, Width - Pad);
        var trackRect = new RectangleF(left, cy - 2f, right - left, 4f);
        using (var path = Theme.RoundedRect(trackRect, 2f))
        using (var bg = new SolidBrush(Color.FromArgb(62, 62, 62)))
        {
            g.FillPath(bg, path);
        }

        float tx = ThumbX;
        if (tx > left)
        {
            var fillRect = new RectangleF(left, cy - 2f, tx - left, 4f);
            using var fillPath = Theme.RoundedRect(fillRect, 2f);
            using var fill = new SolidBrush(Theme.Accent);
            g.FillPath(fill, fillPath);
        }

        if (Focused || _dragging)
        {
            using var ring = new Pen(Color.FromArgb(90, Theme.Accent), 2f);
            g.DrawEllipse(ring, tx - 9.5f, cy - 9.5f, 19f, 19f);
        }

        using (var thumb = new SolidBrush(Color.White))
        {
            g.FillEllipse(thumb, tx - 6.5f, cy - 6.5f, 13f, 13f);
        }
    }

    private void SetFromX(int x)
    {
        float usable = Math.Max(1f, Width - Pad * 2f);
        float ratio = Math.Clamp((x - Pad) / usable, 0f, 1f);
        Value = Minimum + (int)Math.Round(ratio * (Maximum - Minimum));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _dragging = true;
            Focus();
            Capture = true;
            SetFromX(e.X);
            Invalidate();
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging) SetFromX(e.X);
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_dragging)
        {
            _dragging = false;
            Capture = false;
            Invalidate();
        }

        base.OnMouseUp(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        Value += e.Delta > 0 ? 1 : -1;
        base.OnMouseWheel(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Left:
            case Keys.Down:
                Value -= 1;
                e.Handled = true;
                break;
            case Keys.Right:
            case Keys.Up:
                Value += 1;
                e.Handled = true;
                break;
            case Keys.Home:
                Value = Minimum;
                e.Handled = true;
                break;
            case Keys.End:
                Value = Maximum;
                e.Handled = true;
                break;
        }

        base.OnKeyDown(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }
}

public sealed class ColorSwatch : Control
{
    private bool _selected;
    private bool _hover;

    public Color SwatchColor { get; set; } = Color.White;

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

    public ColorSwatch()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor | ControlStyles.StandardClick, true);
        BackColor = Color.Transparent;
        Size = new Size(24, 24);
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_selected)
        {
            using var ring = new Pen(Theme.Accent, 2f);
            g.DrawEllipse(ring, 1f, 1f, Width - 2f, Height - 2f);
        }
        else if (_hover)
        {
            using var ring = new Pen(Theme.BorderLight, 1.5f);
            g.DrawEllipse(ring, 1.5f, 1.5f, Width - 3f, Height - 3f);
        }

        var rect = new RectangleF(4f, 4f, Width - 8f, Height - 8f);
        using var brush = new SolidBrush(SwatchColor);
        g.FillEllipse(brush, rect);
        using var edge = new Pen(Color.FromArgb(90, 255, 255, 255), 1f);
        g.DrawEllipse(edge, rect);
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
