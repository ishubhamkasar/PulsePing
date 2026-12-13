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

    internal MonitorToolDialog(string title, AppTheme theme, Size size)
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
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(3, 4, 3, 4);
        ApplyInputTheme(control);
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
        }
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
        bool close = label == "Close";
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

    private int AddRow(RowStyle style)
    {
        int row = _body.RowCount++;
        _body.RowStyles.Add(style);
        return row;
    }
}
