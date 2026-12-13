namespace PulsePingNative;

internal sealed class MonitorToolDialog : Form
{
    private readonly TableLayoutPanel _body = new()
    {
        Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 2, Padding = new Padding(14)
    };
    private readonly FlowLayoutPanel _actions = new()
    {
        Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(9), WrapContents = true
    };

    internal MonitorToolDialog(string title, AppTheme theme, Size size)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = size;
        MinimumSize = new Size(460, 320);
        BackColor = theme.Background;
        ForeColor = theme.Foreground;
        Font = Typography.Interface(9.5f);
        _body.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(_body);
        Controls.Add(_actions);
        AddButton("Close", Close);
    }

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
        if (label.Length == 0)
        {
            _body.Controls.Add(control, 0, row);
            _body.SetColumnSpan(control, 2);
        }
        else
        {
            _body.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
            _body.Controls.Add(control, 1, row);
        }
    }

    internal void AddList(Control list)
    {
        int row = AddRow(new RowStyle(SizeType.Percent, 100));
        list.Dock = DockStyle.Fill;
        list.MinimumSize = new Size(200, 120);
        _body.Controls.Add(list, 0, row);
        _body.SetColumnSpan(list, 2);
    }

    internal void AddNote(string text)
    {
        int row = AddRow(new RowStyle(SizeType.AutoSize));
        var note = new Label { Text = text, AutoSize = true, MaximumSize = new Size(420, 0), Margin = new Padding(3, 8, 3, 6) };
        _body.Controls.Add(note, 0, row);
        _body.SetColumnSpan(note, 2);
    }

    internal void AddButton(string label, Action action)
    {
        var button = new Button { Text = label, AutoSize = true };
        button.Click += (_, _) => action();
        _actions.Controls.Add(button);
    }

    private int AddRow(RowStyle style)
    {
        int row = _body.RowCount++;
        _body.RowStyles.Add(style);
        return row;
    }
}
