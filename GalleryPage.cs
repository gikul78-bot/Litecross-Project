namespace LiteCross;

public sealed class GalleryPage : UserControl, IMessageFilter
{
    private readonly MainForm _owner;
    private readonly DarkTextBox _searchBox;
    private readonly RoundedButton _newButton;
    private readonly FlowLayoutPanel _cardsPanel;
    private readonly Panel _chipsRow;
    private readonly Panel _searchRow;
    private readonly List<GameChip> _chips = new();
    private readonly List<CrosshairCard> _cards = new();
    private string? _activeGame; // null — раздел «Все»

    public GalleryPage(MainForm owner)
    {
        _owner = owner;
        BackColor = Theme.Bg;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(24, 20, 24, 16),
            BackColor = Theme.Bg
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // Спокойная шапка страницы вместо рекламного блока с градиентом и свечением.
        var header = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = Padding.Empty };
        header.Controls.Add(new Label
        {
            Text = Loc.T("Прицелы", "Crosshairs"),
            Font = Theme.FontTitle,
            ForeColor = Theme.Text,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(0, 0)
        });
        header.Controls.Add(new Label
        {
            Text = Loc.T("Выбери раздел или настрой свой прицел в редакторе.",
                         "Pick a section or build your own crosshair in the editor."),
            Font = Theme.FontRegular,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Bg,
            AutoSize = true,
            Location = new Point(1, 36)
        });
        var editorButton = new RoundedButton
        {
            Text = Loc.T("Открыть редактор", "Open editor"),
            Size = new Size(150, 32),
            CornerRadius = 6,
            FillColor = Theme.Surface,
            HoverColor = Theme.SurfaceHover,
            PressedColor = Theme.SurfaceLight,
            BorderColor = Theme.BorderLight,
            TextColor = Theme.Text,
            Font = Theme.FontRegular
        };
        editorButton.Click += (_, _) => _owner.ShowEditor();
        editorButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        header.Controls.Add(editorButton);
        header.Resize += (_, _) => editorButton.Location = new Point(Math.Max(0, header.ClientSize.Width - editorButton.Width), 4);
        editorButton.Location = new Point(Math.Max(0, header.ClientSize.Width - editorButton.Width), 4);

        // Разделы с играми: «Все» + игры из GameCatalog. Количество прицелов обновляется при пересборке карточек.
        _chipsRow = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = Padding.Empty };
        var allChip = new GameChip { Title = Loc.T("Все", "All"), ShowDot = false, DotColor = Theme.TextMuted };
        allChip.Click += (_, _) => SelectGame(null);
        _chips.Add(allChip);
        _chipsRow.Controls.Add(allChip);
        foreach (string game in GameCatalog.Games)
        {
            string captured = game;
            var chip = new GameChip { Title = GameCatalog.DisplayName(game), ShowDot = true, DotColor = GameCatalog.ColorOf(game) };
            chip.Click += (_, _) => SelectGame(captured);
            _chips.Add(chip);
            _chipsRow.Controls.Add(chip);
        }

        _searchRow = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Margin = Padding.Empty };
        _searchBox = new DarkTextBox
        {
            ShowSearchIcon = true,
            Placeholder = Loc.T("Поиск по названию, стилю или автору", "Search by name, style or author"),
            Location = new Point(0, 6),
            Size = new Size(380, 36)
        };
        _searchBox.TextChanged += (_, _) => RefreshCards(true);
        _searchBox.MouseWheel += ForwardWheel;
        _newButton = new RoundedButton
        {
            Text = Loc.T("Новый прицел", "New crosshair"),
            Size = new Size(148, 36),
            CornerRadius = 6,
            FillColor = Theme.Surface,
            HoverColor = Theme.SurfaceHover,
            PressedColor = Theme.SurfaceLight,
            BorderColor = Theme.BorderLight,
            TextColor = Theme.Text
        };
        _newButton.Click += (_, _) => _owner.AddNewProfile();
        _searchRow.Controls.Add(_searchBox);
        _searchRow.Controls.Add(_newButton);
        _searchRow.Resize += (_, _) => LayoutSearchRow();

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
        _cardsPanel.MouseWheel += ForwardWheel;

        root.Controls.Add(header, 0, 0);
        root.Controls.Add(_chipsRow, 0, 1);
        root.Controls.Add(_searchRow, 0, 2);
        root.Controls.Add(_cardsPanel, 0, 3);
        Controls.Add(root);

        LayoutSearchRow();
        UpdateChipCounts();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Панель карточек создаёт свой хэндл позже страницы, поэтому тёмная полоса прокрутки
        // включается и по её собственному событию HandleCreated.
        Native.TryEnableDarkScrollbars(_cardsPanel);
        _cardsPanel.HandleCreated += (_, _) => Native.TryEnableDarkScrollbars(_cardsPanel);
        Application.AddMessageFilter(this);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        Application.RemoveMessageFilter(this);
        base.OnHandleDestroyed(e);
    }

    public bool PreFilterMessage(ref Message m)
    {
        const int WM_MOUSEWHEEL = 0x020A;
        if (m.Msg == WM_MOUSEWHEEL && Visible && _cardsPanel.IsHandleCreated)
        {
            int delta = (short)((long)m.WParam >> 16);
            if (TryScrollGallery(delta)) return true;
        }

        return false;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (TryScrollGallery(e.Delta)) return;
        base.OnMouseWheel(e);
    }

    private void ForwardWheel(object? sender, MouseEventArgs e)
    {
        if (e is HandledMouseEventArgs h) h.Handled = true;
        TryScrollGallery(e.Delta);
    }

    // Колесо мыши всегда прокручивает галерею, даже если фокус остался в строке поиска.
    private bool TryScrollGallery(int delta)
    {
        if (!_cardsPanel.ClientRectangle.Contains(_cardsPanel.PointToClient(Cursor.Position))) return false;

        int step = Math.Max(1, SystemInformation.MouseWheelScrollLines) * 32;
        int lines = delta / 120;
        if (lines == 0) lines = Math.Sign(delta);
        int current = -_cardsPanel.AutoScrollPosition.Y;
        int max = Math.Max(0, _cardsPanel.DisplayRectangle.Height - _cardsPanel.ClientSize.Height);
        int target = Math.Clamp(current + lines * step, 0, max);
        _cardsPanel.AutoScrollPosition = new Point(0, target);
        return true;
    }

    private void LayoutSearchRow()
    {
        _newButton.Location = new Point(Math.Max(0, _searchRow.ClientSize.Width - _newButton.Width), 6);
        _searchBox.Width = Math.Max(220, _searchRow.ClientSize.Width - _newButton.Width - 12);
        _searchBox.Width = Math.Min(_searchBox.Width, 420);
    }

    private void SelectGame(string? game)
    {
        if (string.Equals(_activeGame, game, StringComparison.Ordinal)) return;
        _activeGame = game;
        _cardsPanel.AutoScrollPosition = new Point(0, 0);
        BuildCards();
    }

    private void UpdateChipCounts()
    {
        var profiles = _owner.Settings.Profiles;
        int x = 0;
        for (int i = 0; i < _chips.Count; i++)
        {
            var chip = _chips[i];
            string? game = i == 0 ? null : GameCatalog.Games[i - 1];
            chip.Count = game == null
                ? profiles.Count
                : profiles.Count(p => string.Equals(GameCatalog.Of(p), game, StringComparison.Ordinal));
            chip.Selected = string.Equals(_activeGame, game, StringComparison.Ordinal);
            // Разделы без прицелов не показываем, чтобы не было пустых чипов (например, после удаления всего набора игры).
            chip.Visible = i == 0 || chip.Count > 0 || chip.Selected;
            if (!chip.Visible) continue;
            chip.Width = chip.PreferredWidth();
            chip.Location = new Point(x, 2);
            x += chip.Width + 6;
            chip.Invalidate();
        }
    }

    public void RefreshCards(bool rebuild)
    {
        if (!rebuild && _cards.Count > 0)
        {
            foreach (var card in _cards)
            {
                card.Selected = card.ProfileIndex == _owner.Settings.ActiveProfileIndex;
                card.Invalidate();
            }

            return;
        }

        BuildCards();
    }

    private void BuildCards()
    {
        _cardsPanel.SuspendLayout();
        var oldControls = _cardsPanel.Controls.Cast<Control>().ToList();
        _cardsPanel.Controls.Clear();
        foreach (var c in oldControls) c.Dispose();
        _cards.Clear();

        UpdateChipCounts();

        string query = _searchBox.Text.Trim();
        var profiles = _owner.Settings.Profiles;

        for (int i = 0; i < profiles.Count; i++)
        {
            var profile = profiles[i];
            string game = GameCatalog.Of(profile);
            if (_activeGame != null && !string.Equals(game, _activeGame, StringComparison.Ordinal))
            {
                continue;
            }

            if (query.Length > 0)
            {
                string displayName = Loc.ProfileName(profile.Name);
                string styleName = profile.Style.DisplayName();
                string gameDisplay = GameCatalog.DisplayName(game);
                // Ищем по сохранённому и отображаемому названию, стилю, разделу (в обоих языках) и автору.
                bool matches =
                    profile.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    displayName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    styleName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    game.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    gameDisplay.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    profile.Style.DisplayNameIn(!Loc.IsEnglish).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (profile.Author?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!matches) continue;
            }

            int index = i;
            var card = new CrosshairCard
            {
                ProfileIndex = index,
                Profile = profile,
                Selected = index == _owner.Settings.ActiveProfileIndex
            };
            card.Click += (_, _) => _owner.SelectProfile(index);
            card.Activated += (_, _) =>
            {
                _owner.SelectProfile(index);
                _owner.ShowEditor();
            };
            _cards.Add(card);
            _cardsPanel.Controls.Add(card);
        }

        if (_cards.Count == 0)
        {
            var empty = new Label
            {
                Text = Loc.T(
                    "Ничего не найдено. Попробуй другой запрос, выбери другой раздел или создай новый прицел.",
                    "Nothing found. Try another query, pick another section or create a new crosshair."),
                Font = Theme.FontRegular,
                ForeColor = Theme.TextMuted,
                BackColor = Theme.Bg,
                AutoSize = true,
                Margin = new Padding(4, 12, 0, 0)
            };
            _cardsPanel.Controls.Add(empty);
        }

        _cardsPanel.ResumeLayout();
    }

    public void OnPageShown()
    {
        if (_cards.Count == 0) BuildCards();
        else RefreshCards(false);
    }
}
