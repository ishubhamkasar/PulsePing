using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace PulsePingNative;

internal sealed class HostStatusToast : IDisposable
{
    private readonly List<HostStatusToastWindow> _visible = new();
    private readonly Queue<StatusEntry> _pending = new();
    private AppTheme _theme = Themes.Light;

    internal void ApplyTheme(AppTheme theme)
    {
        _theme = theme;
        foreach (var toast in _visible) toast.ApplyTheme(theme);
    }

    internal void ShowStatus(StatusEntry entry)
    {
        _pending.Enqueue(entry);
        ShowPending();
    }

    private void ShowPending()
    {
        while (_pending.Count > 0 && _visible.Count < 4 &&
            (_visible.Count == 0 || _visible[^1].HasRoomAbove))
        {
            var toast = new HostStatusToastWindow(Dismiss);
            toast.ApplyTheme(_theme);
            _visible.Add(toast);
            toast.ShowStatus(_pending.Dequeue(), _visible.Count - 1);
        }
    }

    private void Dismiss(HostStatusToastWindow toast)
    {
        if (!_visible.Remove(toast)) return;
        toast.Dispose();
        for (int index = 0; index < _visible.Count; index++)
            _visible[index].PositionOnDesktop(index);
        ShowPending();
    }

    public void Dispose()
    {
        foreach (var toast in _visible) toast.Dispose();
        _visible.Clear();
        _pending.Clear();
    }
}

internal sealed class HostStatusToastWindow : System.Windows.Forms.Form
{
    private readonly System.Windows.Forms.Timer _dismissTimer = new() { Interval = 30_000 };
    private readonly System.Windows.Forms.Timer _fadeTimer = new() { Interval = Motion.FrameMilliseconds };
    private readonly System.Diagnostics.Stopwatch _fadeClock = new();
    // Opaque enough to read over any wallpaper while still feeling light.
    private const double RestingOpacity = .94;
    private readonly CardActionButton _close = new()
    {
        Kind = CardActionKind.Close, AccessibleName = "Dismiss host status notification"
    };
    private AppTheme _theme = Themes.Light;
    private StatusEntry? _entry;

    internal HostStatusToastWindow(Action<HostStatusToastWindow> dismiss)
    {
        Text = "Netping Pro status notification";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.None;
        AccessibleRole = AccessibleRole.Alert;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        _close.Click += (_, _) => dismiss(this);
        _dismissTimer.Tick += (_, _) => dismiss(this);
        _fadeTimer.Tick += (_, _) =>
        {
            float t = (float)(_fadeClock.Elapsed.TotalSeconds / Motion.ToastInSeconds);
            Opacity = RestingOpacity * Motion.EaseOutCubic(t);
            if (t >= 1) _fadeTimer.Stop();
        };
        Controls.Add(_close);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int toolWindow = 0x80, noActivate = 0x08000000;
            var parameters = base.CreateParams;
            parameters.ExStyle |= toolWindow | noActivate;
            return parameters;
        }
    }

    internal void ApplyTheme(AppTheme theme)
    {
        _theme = theme;
        UpdateGlass();
        Invalidate();
    }

    internal void ShowStatus(StatusEntry entry, int index)
    {
        _entry = entry;
        AccessibleName = $"{entry.Host} is {(entry.Status == "Online" ? "up" : "down")}";
        PositionOnDesktop(index);
        UpdateGlass();
        if (!Motion.Disabled && !SystemInformation.HighContrast)
        {
            // Fade in gently rather than popping over the user's work.
            Opacity = 0;
            _fadeClock.Restart();
            _fadeTimer.Start();
        }
        Show();
        PositionOnDesktop(index);
        _dismissTimer.Start();
    }

    private Rectangle WorkArea => (Screen.PrimaryScreen ?? Screen.FromRectangle(Bounds)).WorkingArea;
    internal bool HasRoomAbove => Top - Height - ScalePixels(6) >= WorkArea.Top + ScalePixels(16);

    internal void PositionOnDesktop(int index)
    {
        var workArea = WorkArea;
        int margin = ScalePixels(16);
        int width = Math.Min(workArea.Width - 2 * margin, ScalePixels(320));
        int height = ScalePixels(42);
        SetBounds(workArea.Right - width - margin,
            workArea.Bottom - margin - height - index * (height + ScalePixels(6)), width, height);
    }

    private int ScalePixels(int logical) => (int)Math.Round(logical * DeviceDpi / 96d);

    private void UpdateGlass()
    {
        bool highContrast = SystemInformation.HighContrast;
        if (!_fadeTimer.Enabled) Opacity = highContrast ? 1 : RestingOpacity;
        BackColor = highContrast ? SystemColors.Window : _theme.Toolbar;
        _close.BackColor = BackColor;
        _close.IconColor = highContrast ? SystemColors.WindowText : _theme.Foreground;
        _close.HoverColor = highContrast ? SystemColors.Control : DrawingTools.Mix(BackColor, _theme.Accent, .18f);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (ClientSize.Width == 0 || ClientSize.Height == 0) return;

        using var capsule = DrawingTools.Rounded(
            new RectangleF(0, 0, ClientSize.Width, ClientSize.Height), ClientSize.Height / 2f);
        Region = new Region(capsule);

        int size = ScalePixels(22);
        _close.SetBounds(ClientSize.Width - size - ScalePixels(18), (ClientSize.Height - size) / 2, size, size);
        using var circle = new GraphicsPath();
        circle.AddEllipse(0, 0, size, size);
        _close.Region = new Region(circle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_entry is not { } entry || Width < 10 || Height < 10) return;
        bool online = entry.Status == "Online";
        bool highContrast = SystemInformation.HighContrast;
        Color accent = highContrast ? SystemColors.WindowText : online ? _theme.Online : _theme.Offline;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        float scale = DeviceDpi / 96f;
        g.ScaleTransform(scale, scale);
        float width = ClientSize.Width / scale, height = ClientSize.Height / scale;
        var bounds = new RectangleF(1, 1, width - 2, height - 2);
        using var shell = DrawingTools.Rounded(bounds, bounds.Height / 2f);
        using var rim = new LinearGradientBrush(bounds, highContrast ? accent : Color.FromArgb(215, Color.White),
            highContrast ? accent : Color.FromArgb(45, accent), LinearGradientMode.Vertical);
        using var edge = new Pen(rim, 1.1f);
        g.DrawPath(edge, shell);

        const float centerX = 24;
        float centerY = height / 2;
        if (!highContrast)
        {
            using var halo = new GraphicsPath();
            halo.AddEllipse(centerX - 20, centerY - 20, 40, 40);
            using var glow = new PathGradientBrush(halo)
            {
                CenterColor = Color.FromArgb(115, accent),
                SurroundColors = [Color.FromArgb(0, accent)]
            };
            g.FillPath(glow, halo);
        }
        using var arrow = new Pen(accent, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        float tip = centerY + (online ? -9 : 9);
        float shoulder = centerY + (online ? -2 : 2);
        g.DrawLines(arrow, [new PointF(centerX - 7, shoulder), new PointF(centerX, tip), new PointF(centerX + 7, shoulder)]);
        g.DrawLine(arrow, centerX, tip, centerX, centerY + (online ? 9 : -9));

        using var title = new Font("Segoe UI Variable Text", 13, FontStyle.Bold, GraphicsUnit.Pixel);
        using var detail = new Font("Segoe UI Variable Text", 13, FontStyle.Regular, GraphicsUnit.Pixel);
        using var text = new SolidBrush(highContrast ? SystemColors.WindowText : _theme.Foreground);
        using var label = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center };
        string status = online ? "Host is up" : "Host is down";
        const int textLeft = 46;
        float hostLeft = textLeft + g.MeasureString(status, title).Width + 9;
        g.DrawString(status, title, text, new RectangleF(textLeft, 0, hostLeft - textLeft, height), label);
        g.DrawString(entry.Host, detail, text, new RectangleF(hostLeft, 0, Math.Max(1, width - hostLeft - 44), height), label);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _dismissTimer.Dispose(); _fadeTimer.Dispose(); }
        base.Dispose(disposing);
    }
}
