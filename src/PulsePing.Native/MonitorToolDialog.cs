namespace PulsePingNative;

internal sealed class MonitorToolDialog : Form
{
    private readonly AppTheme _theme;
    private readonly TableLayoutPanel _body = new()
    {
        Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 2, Padding = new Padding(18, 16, 18, 8)
    };
    private readonly FlowLayoutPanel _actions = new()
    {
        Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(14, 10, 14, 14), WrapContents = true,
        FlowDirection = FlowDirection.RightToLeft
    };

    internal MonitorToolDialog(string title, AppTheme theme, Size size, string? glyph = null, string? subtitle = null)
    {
        // Controls are added after construction, so DPI scaling is applied once in OnLoad.
        SuspendLayout();
        _theme = theme;
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = size;
        MinimumSize = new Size(460, 320);
        BackColor = theme.Background;
        ForeColor = theme.Foreground;
        Font = Typography.Interface(9.5f);
        ShowIcon = false;
        ShowInTaskbar = false;
        _actions.BackColor = DrawingTools.Mix(theme.Background, theme.Toolbar, .6f);
        _actions.Paint += (_, e) =>
        {
            using var pen = new Pen(theme.Border);
            e.Graphics.DrawLine(pen, 0, 0, _actions.Width, 0);
        };
        _body.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(_body);
        if (glyph is not null)
        {
            var header = new DialogHeader(theme, glyph, title, subtitle ?? "")
                { Dock = DockStyle.Top, Height = 64, Margin = Padding.Empty, BackColor = theme.Background };
            var headerHost = new Panel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(18, 6, 18, 0), BackColor = theme.Background };
            headerHost.Controls.Add(header);
            Controls.Add(headerHost);
        }
        Controls.Add(_actions);
        AddButton("Close", Close);
    }

    protected override void OnLoad(EventArgs e)
    {
        float scale = DeviceDpi / 96f;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(false);
        foreach (var list in _body.Controls.OfType<ListView>())
            foreach (ColumnHeader column in list.Columns)
                column.Width = (int)Math.Round(column.Width * scale);
        PerformLayout();
        UpdateBodyScroll();
        _body.SizeChanged += (_, _) => UpdateBodyScroll();
        base.OnLoad(e);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_theme.Background.GetBrightness() >= .45f || SystemInformation.HighContrast) return;
        // Dark caption bar keeps the tool windows consistent with the dark dashboard.
        int enabled = 1;
        try { _ = DwmSetWindowAttribute(Handle, 20, ref enabled, sizeof(int)); } catch { }
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int valueSize);

    internal TextBox AddText(string label, string text = "")
    {
        var input = new TextBox { Text = text };
        Add(label, input);
        return input;
    }

    internal void Add(string label, Control control)
    {
        int row = AddRow(new RowStyle(SizeType.AutoSize));
        control.AccessibleName = label.Length == 0 ? control.Text : label;
        ApplyInputTheme(control);
        if (control is TextBox textBox && !SystemInformation.HighContrast)
            control = new InputShell(_theme, textBox) { AccessibleName = textBox.AccessibleName };
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(3, 4, 3, 4);
        if (label.Length == 0)
        {
            _body.Controls.Add(control, 0, row);
            _body.SetColumnSpan(control, 2);
        }
        else
        {
            _body.Controls.Add(new Label
            {
                Text = label, AutoSize = true, Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 4, 16, 4), ForeColor = _theme.Foreground
            }, 0, row);
            _body.Controls.Add(control, 1, row);
        }
    }

    internal void AddList(Control list)
    {
        int row = AddRow(new RowStyle(SizeType.Percent, 100));
        list.Dock = DockStyle.Fill;
        list.MinimumSize = new Size(200, 120);
        list.Margin = new Padding(3, 3, 3, 10);
        ApplyInputTheme(list);
        if (list is ListView view)
        {
            view.BorderStyle = BorderStyle.FixedSingle;
            view.GridLines = false;
            if (!SystemInformation.HighContrast) StyleListView(view);
        }
        else if (list is ListBox box && !SystemInformation.HighContrast)
            StyleListBox(box);
        _body.Controls.Add(list, 0, row);
        _body.SetColumnSpan(list, 2);
    }

    internal void AddNote(string text)
    {
        int row = AddRow(new RowStyle(SizeType.AutoSize));
        var note = new Label
        {
            Text = text, AutoSize = true, MaximumSize = new Size(480, 0), Margin = new Padding(3, 10, 3, 6),
            ForeColor = _theme.Muted
        };
        _body.Controls.Add(note, 0, row);
        _body.SetColumnSpan(note, 2);
    }

    internal void AddButton(string label, Action action)
    {
        bool close = label == "Close" || label.StartsWith("Remove", StringComparison.Ordinal);
        var button = new Button
        {
            Text = label, AutoSize = false, Padding = Padding.Empty,
            Size = new Size(Math.Max(92, (int)Math.Ceiling(TextRenderer.MeasureText(label, Font).Width * 96d / DeviceDpi) + 32), 32),
            Margin = new Padding(6, 0, 0, 0), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        if (!SystemInformation.HighContrast)
        {
            button.BackColor = close ? DrawingTools.Mix(_theme.Card, _theme.Accent, .05f) : _theme.Accent;
            button.ForeColor = close ? _theme.Foreground : Color.White;
            button.FlatAppearance.BorderColor = close ? _theme.Border : _theme.Accent;
            button.FlatAppearance.MouseOverBackColor = close
                ? DrawingTools.Mix(_theme.Card, _theme.Accent, .12f) : _theme.AccentHover;
        }
        button.Click += (_, _) => action();
        _actions.Controls.Add(button);
    }

    private Color StatusTone(string status) =>
        status.StartsWith("Online", StringComparison.OrdinalIgnoreCase) || status.Contains("recovered", StringComparison.OrdinalIgnoreCase)
            || status.Contains("sent", StringComparison.OrdinalIgnoreCase) ? _theme.Online
        : status.StartsWith("Offline", StringComparison.OrdinalIgnoreCase) || status.Contains("failed", StringComparison.OrdinalIgnoreCase) ? _theme.Offline
        : status.StartsWith("Alert", StringComparison.OrdinalIgnoreCase) || status.Contains("skipped", StringComparison.OrdinalIgnoreCase) ? Color.FromArgb(214, 140, 20)
        : _theme.Muted;

    // Owner-drawn rows: roomier height, themed header, and a coloured dot for status text.
    private void StyleListView(ListView view)
    {
        view.OwnerDraw = true;
        view.BorderStyle = BorderStyle.None;
        view.SmallImageList = new ImageList { ImageSize = new Size(1, (int)Math.Round(28 * DeviceDpi / 96f)) };
        view.DrawColumnHeader += (_, e) =>
        {
            using var fill = new SolidBrush(DrawingTools.Mix(_theme.Card, _theme.Background, .5f));
            e.Graphics.FillRectangle(fill, e.Bounds);
            using var line = new Pen(_theme.Border);
            e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            using var font = Typography.Interface(8f, FontStyle.Bold);
            TextRenderer.DrawText(e.Graphics, e.Header?.Text.ToUpperInvariant() ?? "", font,
                Rectangle.Inflate(e.Bounds, -8, 0), _theme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        };
        view.DrawItem += (_, e) => { };
        // Stretch the last column so the themed header spans the full width.
        void FillWidth()
        {
            if (view.Columns.Count == 0) return;
            int others = view.Columns.Cast<ColumnHeader>().Take(view.Columns.Count - 1).Sum(column => column.Width);
            int width = view.ClientSize.Width - others;
            if (width > 40) view.Columns[^1].Width = width;
        }
        view.Resize += (_, _) => FillWidth();
        view.HandleCreated += (_, _) => view.BeginInvoke(FillWidth);
        view.DrawSubItem += (_, e) =>
        {
            if (e.Item is null || e.SubItem is null) return;
            bool selected = e.Item.Selected;
            Color back = selected ? DrawingTools.Mix(_theme.Input, _theme.Accent, .14f)
                : e.ItemIndex % 2 == 1 ? DrawingTools.Mix(_theme.Input, _theme.Background, .35f) : _theme.Input;
            using (var fill = new SolidBrush(back)) e.Graphics.FillRectangle(fill, e.Bounds);
            var bounds = Rectangle.Inflate(e.Bounds, -8, 0);
            bool status = e.ColumnIndex == view.Columns.Count - 1;
            if (status)
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                int dot = (int)Math.Round(8 * DeviceDpi / 96f);
                using var tone = new SolidBrush(StatusTone(e.SubItem.Text));
                e.Graphics.FillEllipse(tone, bounds.X, bounds.Y + (bounds.Height - dot) / 2, dot, dot);
                bounds.X += dot + (int)(8 * DeviceDpi / 96f);
                bounds.Width -= dot + (int)(8 * DeviceDpi / 96f);
            }
            using var font = e.ColumnIndex == 1 ? Typography.Interface(9.5f, FontStyle.Bold) : Typography.Interface(9.5f);
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, font, bounds,
                e.ColumnIndex == 0 ? _theme.Muted : _theme.Foreground,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        };
    }

    private void StyleListBox(ListBox box)
    {
        box.DrawMode = DrawMode.OwnerDrawFixed;
        box.BorderStyle = BorderStyle.None;
        box.ItemHeight = (int)Math.Round(30 * DeviceDpi / 96f);
        box.IntegralHeight = false;
        box.DrawItem += (_, e) =>
        {
            Color back = _theme.Input;
            using (var fill = new SolidBrush(back)) e.Graphics.FillRectangle(fill, e.Bounds);
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            float scale = DeviceDpi / 96f;
            if (selected)
            {
                var rect = new RectangleF(e.Bounds.X + 4 * scale, e.Bounds.Y + 2 * scale, e.Bounds.Width - 8 * scale, e.Bounds.Height - 4 * scale);
                using var path = DrawingTools.Rounded(rect, 5 * scale);
                using var fill = new SolidBrush(DrawingTools.Mix(_theme.Input, _theme.Accent, .14f));
                e.Graphics.FillPath(fill, path);
                using var bar = new SolidBrush(_theme.Accent);
                e.Graphics.FillRectangle(bar, rect.X, rect.Y + rect.Height * .25f, 3 * scale, rect.Height * .5f);
            }
            var textBounds = new Rectangle(e.Bounds.X + (int)(16 * scale), e.Bounds.Y, e.Bounds.Width - (int)(20 * scale), e.Bounds.Height);
            using var font = Typography.Interface(9.5f, selected ? FontStyle.Bold : FontStyle.Regular);
            TextRenderer.DrawText(e.Graphics, box.Items[e.Index]?.ToString() ?? "", font, textBounds, _theme.Foreground,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        };
    }

    private void ApplyInputTheme(Control control)
    {
        if (SystemInformation.HighContrast) return;
        if (control is CheckBox or Label)
        {
            control.ForeColor = _theme.Foreground;
            return;
        }
        control.BackColor = _theme.Input;
        control.ForeColor = _theme.Foreground;
        if (control is TextBox text) text.BorderStyle = BorderStyle.FixedSingle;
    }

    // The body only scrolls when its rows really overflow; otherwise a stray light
    // scrollbar showed beside short forms, which stood out in the dark theme.
    private bool _sizingBody;
    private void UpdateBodyScroll()
    {
        if (_sizingBody || !_body.IsHandleCreated) return;
        _sizingBody = true;
        try
        {
            int needed = _body.GetPreferredSize(new Size(_body.ClientSize.Width, 0)).Height;
            bool overflow = needed > _body.Height + 1;
            if (_body.AutoScroll != overflow) _body.AutoScroll = overflow;
        }
        finally { _sizingBody = false; }
    }

    private int AddRow(RowStyle style)
    {
        int row = _body.RowCount++;
        _body.RowStyles.Add(style);
        return row;
    }
}
