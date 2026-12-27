namespace LiteCross;

public sealed class CursorsPage : UserControl
{
    private readonly MainForm _owner;
    private readonly FlowLayoutPanel _cardsPanel;
    private readonly List<CursorCard> _cards = new();

    public CursorsPage(MainForm owner)
    {
        _owner = owner;
        BackColor = Theme.Bg;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(24, 20, 24, 16),
            BackColor = Theme.Bg
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var header = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = Padding.Empty };
        header.Controls.Add(new Label
        {
            Text = "Курсоры",
            Font = Theme.FontTitle,
            ForeColor = Theme.Text,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(0, 0)
        });
        header.Controls.Add(new Label
        {
            Text = "Системный курсор Windows в один клик: выбери набор — он применится сразу и останется до ручного сброса.",
            Font = Theme.FontRegular,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(1, 36)
        });

        _cardsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Bg,
            AutoScroll = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 4, 0, 0),
            Margin = Padding.Empty
        };

        root.Controls.Add(header, 0, 0);
        root.Controls.Add(_cardsPanel, 0, 1);
        Controls.Add(root);

        BuildCards();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.TryEnableDarkScrollbars(_cardsPanel);
        _cardsPanel.HandleCreated += (_, _) => Native.TryEnableDarkScrollbars(_cardsPanel);
    }

    private void BuildCards()
    {
        _cardsPanel.SuspendLayout();
        var oldControls = _cardsPanel.Controls.Cast<Control>().ToList();
        _cardsPanel.Controls.Clear();
        foreach (var c in oldControls) c.Dispose();
        _cards.Clear();

        // Первая карточка — сброс на стандартные курсоры Windows (Aero).
        var standard = new CursorCard
        {
            Scheme = null,
            PreviewPath = CursorManager.StandardPointerPath,
            Title = "Стандартный",
            Subtitle = "Курсоры Windows (Aero)"
        };
        standard.Click += (_, _) => _owner.SelectCursorScheme(null);
        _cards.Add(standard);
        _cardsPanel.Controls.Add(standard);

        foreach (var scheme in CursorCatalog.Schemes)
        {
            var captured = scheme;
            var card = new CursorCard
            {
                Scheme = scheme,
                PreviewPath = CursorManager.PointerPath(scheme),
                Title = scheme.Title,
                Subtitle = scheme.Subtitle
            };
            card.Click += (_, _) => _owner.SelectCursorScheme(captured);
            _cards.Add(card);
            _cardsPanel.Controls.Add(card);
        }

        _cardsPanel.ResumeLayout();
        RefreshSelection();
    }

    public void RefreshSelection()
    {
        string? selected = _owner.Settings.SelectedCursor;
        bool standardActive = string.IsNullOrEmpty(selected) && CursorManager.IsStandardApplied();
        foreach (var card in _cards)
        {
            bool isSelected = card.Scheme != null
                ? string.Equals(card.Scheme.Id, selected, StringComparison.Ordinal)
                : standardActive;
            card.Selected = isSelected;
        }
    }

    public void OnPageShown()
    {
        // Сверяем выделение с реальным состоянием курсоров Windows: если их поменяли в панели управления
        // или выбрали другой набор, карточка «Стандартный» снова становится активной.
        string? detected = CursorManager.DetectAppliedSchemeId();
        if (!string.Equals(detected, _owner.Settings.SelectedCursor, StringComparison.Ordinal))
        {
            _owner.Settings.SelectedCursor = detected;
            _owner.SaveSettingsDebounced();
        }

        RefreshSelection();
    }
}
