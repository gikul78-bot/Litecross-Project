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
            Text = Loc.T("Курсоры", "Cursors"),
            Font = Theme.FontTitle,
            ForeColor = Theme.Text,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(0, 0)
        });
        header.Controls.Add(new Label
        {
            Text = Loc.T(
                "Системный курсор Windows в один клик: выбери пак — он применится сразу и останется до нажатия «Сбросить курсор».",
                "Windows system cursors in one click: pick a pack — it applies immediately and stays until you press “Reset cursor”."),
            Font = Theme.FontRegular,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(1, 36)
        });

        // Кнопка ручного сброса: возвращает стандартные курсоры Windows (Aero).
        var resetButton = new RoundedButton
        {
            Text = Loc.T("Сбросить курсор", "Reset cursor"),
            Size = new Size(150, 32),
            CornerRadius = 6,
            FillColor = Theme.Surface,
            HoverColor = Theme.SurfaceHover,
            PressedColor = Theme.SurfaceLight,
            BorderColor = Theme.BorderLight,
            TextColor = Theme.Text,
            Font = Theme.FontRegular
        };
        resetButton.Click += (_, _) => _owner.SelectCursorScheme(null);
        resetButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        header.Controls.Add(resetButton);
        header.Resize += (_, _) => resetButton.Location = new Point(Math.Max(0, header.ClientSize.Width - resetButton.Width), 4);
        resetButton.Location = new Point(Math.Max(0, header.ClientSize.Width - resetButton.Width), 4);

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

        // Файлы нужны уже для превью карточек, поэтому распаковываем встроенный архив сразу.
        CursorManager.EnsureExtracted();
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

        // Только паки из архивов пользователя: OutLier Lightsout v2, OutLier и Modest Dark.
        foreach (var scheme in CursorCatalog.Schemes)
        {
            var captured = scheme;
            int count = CursorCatalog.FilesOf(scheme).Length;
            var card = new CursorCard
            {
                Scheme = scheme,
                PreviewPaths = CursorCatalog.FilesOf(scheme).Select(CursorManager.PathOf).ToArray(),
                Title = scheme.Title,
                Subtitle = Loc.T(scheme.Subtitle, $"{count} cursors")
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
        foreach (var card in _cards)
        {
            card.Selected = card.Scheme != null && string.Equals(card.Scheme.Id, selected, StringComparison.Ordinal);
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
