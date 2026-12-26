using System.Drawing.Drawing2D;

namespace LiteCross;

public sealed class DarkComboBox : Control
{
    private readonly List<object> _items = new();
    private int _selectedIndex = -1;
    private bool _hover;
    private PopupForm? _popup;

    public List<object> Items => _items;
    public int DropDownWidth { get; set; }
    public event EventHandler? SelectedIndexChanged;

    public int SelectedIndex
    {
        get => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _selectedIndex : -1;
        set
        {
            int v = value < 0 || value >= _items.Count ? -1 : value;
            if (v == SelectedIndex)
            {
                Invalidate();
                return;
            }

            _selectedIndex = v;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public object? SelectedItem
    {
        get
        {
            int i = SelectedIndex;
            return i >= 0 ? _items[i] : null;
        }
        set => SelectedIndex = value == null ? -1 : _items.IndexOf(value);
    }

    public DarkComboBox()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable |
            ControlStyles.StandardClick, true);
        BackColor = Color.Transparent;
        Height = 30;
        Font = Theme.FontRegular;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    public static string GetItemText(object? item) => item?.ToString() ?? string.Empty;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Theme.RoundedRect(rect, 9f);
        bool open = _popup != null;
        using (var bg = new SolidBrush(_hover || open ? Theme.SurfaceHover : Theme.Surface))
        {
            g.FillPath(bg, path);
        }

        Color borderColor = open ? Theme.Accent : (_hover ? Theme.BorderLight : Theme.Border);
        using (var pen = new Pen(borderColor, open ? 1.4f : 1f))
        {
            g.DrawPath(pen, path);
        }

        int idx = SelectedIndex;
        string text = idx >= 0 ? GetItemText(_items[idx]) : string.Empty;
        TextRenderer.DrawText(
            g, text, Font,
            new Rectangle(12, 0, Math.Max(10, Width - 40), Height),
            idx >= 0 ? Theme.Text : Theme.TextDim,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        float ax = Width - 18f;
        float ay = Height / 2f - 1f;
        using var arrowPen = new Pen(_hover || open ? Theme.Text : Theme.TextMuted, 1.6f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        g.DrawLines(arrowPen, new[]
        {
            new PointF(ax - 4f, ay - 2f),
            new PointF(ax, ay + 2.5f),
            new PointF(ax + 4f, ay - 2f)
        });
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

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            Focus();
            TogglePopup();
        }

        base.OnMouseDown(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Space:
            case Keys.Enter:
            case Keys.Down when e.Alt:
                OpenPopup();
                e.Handled = true;
                break;
            case Keys.Down:
                if (SelectedIndex < _items.Count - 1) SelectedIndex++;
                e.Handled = true;
                break;
            case Keys.Up:
                if (SelectedIndex > 0) SelectedIndex--;
                e.Handled = true;
                break;
            case Keys.Escape:
                if (_popup != null) _popup.Close();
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

    private void TogglePopup()
    {
        if (_popup != null)
        {
            _popup.Close();
            return;
        }

        OpenPopup();
    }

    private void OpenPopup()
    {
        if (_popup != null || _items.Count == 0) return;

        var popup = new PopupForm(this);
        int width = Math.Max(Width, DropDownWidth);
        int height = Math.Min(_items.Count * 30 + 2, 300);

        var below = PointToScreen(new Point(0, Height + 4));
        var workingArea = Screen.FromControl(this).WorkingArea;
        int x = Math.Clamp(below.X, workingArea.Left, Math.Max(workingArea.Left, workingArea.Right - width));
        int y = below.Y;
        if (y + height > workingArea.Bottom)
        {
            int above = PointToScreen(Point.Empty).Y - height - 4;
            y = Math.Max(workingArea.Top, above);
        }

        _popup = popup;
        popup.ShowPopup(new Rectangle(x, y, width, height), SelectedIndex);
        Invalidate();
    }

    private void NotifyPopupClosed(PopupForm popup)
    {
        if (ReferenceEquals(_popup, popup)) _popup = null;
        Invalidate();
    }

    private sealed class PopupForm : Form
    {
        private readonly DarkComboBox _combo;
        private readonly ListBox _list;

        public PopupForm(DarkComboBox combo)
        {
            _combo = combo;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.BorderLight;
            Padding = new Padding(1);
            KeyPreview = true;

            _list = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = Theme.Surface,
                ForeColor = Theme.Text,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 30,
                IntegralHeight = false,
                Font = combo.Font,
                TabStop = false
            };
            foreach (var item in combo._items) _list.Items.Add(item);
            _list.DrawItem += List_DrawItem;
            _list.HandleCreated += (_, _) => Native.TryEnableDarkScrollbars(_list);
            _list.MouseMove += (_, e) =>
            {
                int idx = _list.IndexFromPoint(e.Location);
                if (idx >= 0 && idx != _list.SelectedIndex) _list.SelectedIndex = idx;
            };
            _list.MouseClick += (_, e) =>
            {
                int idx = _list.IndexFromPoint(e.Location);
                if (idx >= 0)
                {
                    _combo.SelectedIndex = idx;
                    Close();
                }
            };
            _list.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    if (_list.SelectedIndex >= 0) _combo.SelectedIndex = _list.SelectedIndex;
                    Close();
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    Close();
                    e.Handled = true;
                }
            };
            Controls.Add(_list);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.TryEnableRoundedCorners(Handle);
        }

        public void ShowPopup(Rectangle bounds, int selectedIndex)
        {
            Bounds = bounds;
            Show(_combo.FindForm());
            if (selectedIndex >= 0 && selectedIndex < _list.Items.Count)
            {
                _list.SelectedIndex = selectedIndex;
                int visible = Math.Max(1, _list.ClientSize.Height / Math.Max(1, _list.ItemHeight));
                _list.TopIndex = Math.Clamp(selectedIndex - visible / 2, 0, Math.Max(0, _list.Items.Count - visible));
            }

            _list.Focus();
        }

        private void List_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (var bg = new SolidBrush(selected ? Theme.SurfaceLight : Theme.Surface))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
            }

            TextRenderer.DrawText(
                e.Graphics, GetItemText(_combo._items[e.Index]), _combo.Font,
                new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height),
                selected ? Theme.Text : Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _combo.NotifyPopupClosed(this);
            base.OnFormClosed(e);
        }
    }
}
