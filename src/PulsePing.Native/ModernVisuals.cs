// Netping Pro - native Windows ICMP monitor
// Copyright (C) 2026 Shubham Kasar
// SPDX-License-Identifier: GPL-3.0-only
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace PulsePingNative;

// The Modern style's console: a dark navy "PING LOG" panel under the cards that streams
// ping-style reply lines. Collapsible from its header (click, Enter or Space).
internal sealed class PingLogPanel : Control
{
    private const int MaxLines = 240;
    private int _visibleLines = 5;
    private const float LineHeight = 17, HeaderHeight = 30, Inset = 8, BottomPad = 8;
    internal readonly record struct LogLine(DateTime Time, string Host, bool Success, long Latency, object? Source);
    private readonly List<LogLine> _lines = [];
    // Lines of popped-out monitors stay here but are hidden; they reappear when the monitor docks back.
    private readonly HashSet<object> _hidden = new(ReferenceEqualityComparer.Instance);
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = Motion.FrameMilliseconds };
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private double _lastLine = double.NegativeInfinity, _lastTick;
    private float _openness = 1, _openTarget = 1;
    private AppTheme _theme = Themes.ModernLight;
    private bool _hovered;

    public PingLogPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        AccessibleName = "Ping log";
        AccessibleRole = AccessibleRole.Grouping;
        AccessibleDescription = "Live ping replies. Press Enter to collapse or expand.";
        _timer.Tick += (_, _) => Step();
        UpdateHeight();
    }

    internal bool Expanded => _openTarget > .5f;

    // Raised when the user opens or folds the log, so the choice can be remembered.
    internal event Action<bool>? UserToggled;

    // How many reply lines the open log shows; the window picks this from its height.
    internal void SetVisibleLines(int lines)
    {
        lines = Math.Clamp(lines, 2, 8);
        if (lines == _visibleLines) return;
        _visibleLines = lines;
        UpdateHeight();
        Invalidate();
    }

    // Restores the remembered choice (open unless the user folded it).
    internal void SetUserOpen(bool open)
    {
        _userOpen = open;
        _roomy = null;
    }

    internal void ApplyTheme(AppTheme theme)
    {
        _theme = theme;
        BackColor = theme.Background;
        Invalidate();
    }

    internal void Add(string host, PingEvent sample, object? source = null)
    {
        _lines.Add(new LogLine(sample.Time, host, sample.Success, sample.Latency, source));
        if (_lines.Count > MaxLines) _lines.RemoveAt(0);
        if (source is not null && _hidden.Contains(source)) return;
        _lastLine = _clock.Elapsed.TotalSeconds;
        AccessibleDescription = sample.Success
            ? $"Reply from {host}: time {sample.Latency} ms"
            : $"Request to {host} timed out";
        if (Visible && Expanded) StartAnimation();
        else Invalidate(new Rectangle(0, 0, Width, Dpi(HeaderHeight + Inset)));
    }

    internal void Clear() { _lines.Clear(); Invalidate(); }

    internal LogLine[] LinesFrom(object source) => _lines.Where(line => ReferenceEquals(line.Source, source)).ToArray();

    // Carries recent history into a new log (a popped-out monitor) without replaying the slide-in.
    internal void Seed(IEnumerable<LogLine> lines)
    {
        _lines.AddRange(lines);
        if (_lines.Count > MaxLines) _lines.RemoveRange(0, _lines.Count - MaxLines);
        Invalidate();
    }

    internal void SetSourceHidden(object source, bool hidden)
    {
        if (hidden ? _hidden.Add(source) : _hidden.Remove(source)) Invalidate();
    }

    internal int ShownLineCount => _lines.Count(IsShown);
    private bool IsShown(LogLine line) => line.Source is null || !_hidden.Contains(line.Source);

    internal void Toggle()
    {
        _userOpen = !Expanded;
        _openTarget = _userOpen ? 1 : 0;
        StartAnimation();
        UserToggled?.Invoke(_userOpen);
    }

    // Short windows give the space to the monitors: the log folds to its header when the
    // window gets short and reopens (if the user left it open) when there is room again.
    private bool? _roomy;
    private bool _userOpen = true;
    // Hidden by style or by a very short window: zero height, so docking gives the space back
    // even before the window is shown (Visible alone is ignored on an unshown parent).
    private bool _present = true;
    internal void SetPresent(bool present)
    {
        _present = present;
        Visible = present;
        TabStop = present;
        UpdateHeight();
    }

    internal void AutoFit(bool roomy)
    {
        if (_roomy == roomy) return;
        _roomy = roomy;
        _openTarget = roomy && _userOpen ? 1 : 0;
        if (!IsHandleCreated || !Visible || FindForm() is not { Visible: true })
        {
            _openness = _openTarget;
            UpdateHeight();
            Invalidate();
        }
        else StartAnimation();
    }

    private int Dpi(float logical) => (int)Math.Round(logical * DeviceDpi / 96f);
    internal float ExpandedHeight => Inset + HeaderHeight + _visibleLines * LineHeight + BottomPad + Inset;
    private float CollapsedHeight => Inset + HeaderHeight + Inset;

    private void UpdateHeight()
    {
        float height = !_present ? 0 : CollapsedHeight + (ExpandedHeight - CollapsedHeight) * Motion.SmoothStep(_openness);
        int target = Dpi(height);
        if (Height != target) Height = target;
    }

    protected override void OnDpiChangedAfterParent(EventArgs e) { base.OnDpiChangedAfterParent(e); UpdateHeight(); }

    private void StartAnimation()
    {
        if (_timer.Enabled) return;
        _lastTick = _clock.Elapsed.TotalSeconds;
        _timer.Start();
    }

    private void Step()
    {
        double now = _clock.Elapsed.TotalSeconds;
        double elapsed = Math.Min(.05, now - _lastTick);
        _lastTick = now;
        if (FindForm() is { WindowState: FormWindowState.Minimized } || !Visible)
        {
            _openness = _openTarget;
            UpdateHeight();
            _timer.Stop();
            return;
        }
        _openness = HoverAnimator.Toward(_openness, _openTarget, elapsed, .22);
        UpdateHeight();
        Invalidate();
        if (_openness == _openTarget && now - _lastLine > .32) _timer.Stop();
    }

    protected override void OnClick(EventArgs e) { base.OnClick(e); Focus(); Toggle(); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Enter or Keys.Space) { e.Handled = e.SuppressKeyPress = true; Toggle(); }
        base.OnKeyDown(e);
    }
    protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        float scale = DeviceDpi / 96f;
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        float width = Width / scale, height = Height / scale;
        var panel = new RectangleF(Inset, Inset * .5f, Math.Max(1, width - 2 * Inset), Math.Max(1, height - Inset * 1.5f));
        bool dark = _theme.IsDark;
        Color navy = dark ? Color.FromArgb(10, 8, 22) : Color.FromArgb(22, 19, 47);
        if (_hovered) navy = DrawingTools.Mix(navy, Color.White, .03f);
        using var shell = DrawingTools.Rounded(panel, 12);
        using (var fill = new SolidBrush(navy)) g.FillPath(fill, shell);
        if (dark) { using var rim = new Pen(Color.FromArgb(46, 42, 76)); g.DrawPath(rim, shell); }
        if (Focused && ShowFocusCues)
        {
            using var ring = new Pen(_theme.Accent, 1.5f);
            using var ringPath = DrawingTools.Rounded(RectangleF.Inflate(panel, 1.5f, 1.5f), 13.5f);
            g.DrawPath(ring, ringPath);
        }

        Color title = Color.FromArgb(138, 135, 166), text = Color.FromArgb(201, 198, 230);
        Color good = Color.FromArgb(52, 211, 153), bad = Color.FromArgb(251, 113, 133);
        // Typographic layout, but keep trailing spaces so "Reply from " and the host do not touch.
        using var typographic = (StringFormat)StringFormat.GenericTypographic.Clone();
        typographic.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        using var headFont = new Font("Segoe UI Variable Text", 7.2f * 96f / 72f, FontStyle.Bold, GraphicsUnit.Pixel);
        float headY = panel.Top + (HeaderHeight - 10) / 2f;
        // Letter-spaced uppercase title, drawn glyph by glyph.
        float cx = panel.Left + 14;
        using (var titleBrush = new SolidBrush(title))
            foreach (char c in "PING LOG")
            {
                string s = c.ToString();
                g.DrawString(s, headFont, titleBrush, cx, headY, typographic);
                cx += (c == ' ' ? 4 : g.MeasureString(s, headFont, PointF.Empty, typographic).Width) + 1.6f;
            }
        bool live = _clock.Elapsed.TotalSeconds - _lastLine < 3;
        string state = live ? "●  LIVE" : "●  IDLE";
        SizeF stateSize = g.MeasureString(state, headFont, PointF.Empty, typographic);
        float chevronX = panel.Right - 20;
        using (var stateBrush = new SolidBrush(live ? good : title))
            g.DrawString(state, headFont, stateBrush, chevronX - 10 - stateSize.Width, headY, typographic);
        // Chevron rotates between collapsed (right) and expanded (down).
        var saved = g.Save();
        g.TranslateTransform(chevronX, panel.Top + HeaderHeight / 2f);
        g.RotateTransform(90 * Motion.SmoothStep(_openness) - 90);
        using (var chevron = new Pen(title, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            g.DrawLines(chevron, [new PointF(-3.5f, -2f), new PointF(0, 2f), new PointF(3.5f, -2f)]);
        g.Restore(saved);

        var shown = new List<LogLine>(_visibleLines + 1);
        for (int i = _lines.Count - 1; i >= 0 && shown.Count <= _visibleLines; i--)
            if (IsShown(_lines[i])) shown.Add(_lines[i]);
        if (_openness <= 0 || shown.Count == 0)
        {
            if (_openness > .4f && shown.Count == 0)
            {
                using var hint = new Font(Typography.MonoFamily, 8f * 96f / 72f, GraphicsUnit.Pixel);
                using var hintBrush = new SolidBrush(Color.FromArgb((int)(255 * _openness), title));
                g.DrawString("Replies appear here as hosts are pinged.", hint, hintBrush, panel.Left + 14, panel.Top + HeaderHeight + 2, typographic);
            }
            return;
        }

        var body = new RectangleF(panel.Left + 10, panel.Top + HeaderHeight - 2, panel.Width - 20, panel.Bottom - (panel.Top + HeaderHeight - 2) - 6);
        g.SetClip(body, CombineMode.Intersect);
        using var mono = new Font(Typography.MonoFamily, 8.2f * 96f / 72f, GraphicsUnit.Pixel);
        using var monoBold = new Font(Typography.MonoFamily, 8.2f * 96f / 72f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var textBrush = new SolidBrush(Color.FromArgb((int)(255 * Math.Clamp(_openness * 1.4f, 0, 1)), text));
        using var timeBrush = new SolidBrush(Color.FromArgb((int)(255 * Math.Clamp(_openness * 1.4f, 0, 1)), title));
        using var hostBrush = new SolidBrush(Color.White);
        using var goodBrush = new SolidBrush(good);
        using var badBrush = new SolidBrush(bad);
        // The newest line slides up into place; older lines ride along.
        float slide = Motion.Disabled ? 0 : (1 - Motion.EaseOutCubic((float)((_clock.Elapsed.TotalSeconds - _lastLine) / .3))) * LineHeight;
        bool showTime = body.Width > 360;
        int count = shown.Count;
        float bottomY = panel.Top + HeaderHeight + _visibleLines * LineHeight - 2;
        for (int i = 0; i < count; i++)
        {
            var line = shown[i];
            float y = bottomY - (i + 1) * LineHeight + slide;
            float lx = panel.Left + 14;
            int alpha = i == 0 && slide > 0 ? (int)(255 * (1 - slide / LineHeight)) : 255;
            if (showTime)
            {
                g.DrawString(line.Time.ToString("HH:mm:ss"), mono, timeBrush, lx, y, typographic);
                lx += g.MeasureString("00:00:00", mono, PointF.Empty, typographic).Width + 12;
            }
            void Part(string s, Font f, Brush b)
            {
                if (alpha < 255 && b is SolidBrush solid)
                {
                    using var faded = new SolidBrush(Color.FromArgb(alpha * solid.Color.A / 255, solid.Color));
                    g.DrawString(s, f, faded, lx, y, typographic);
                }
                else g.DrawString(s, f, b, lx, y, typographic);
                lx += g.MeasureString(s, f, PointF.Empty, typographic).Width;
            }
            if (line.Success)
            {
                Part("Reply from ", mono, textBrush);
                Part(line.Host, monoBold, hostBrush);
                Part(": bytes=32 time=", mono, textBrush);
                Part($"{line.Latency} ms", monoBold, goodBrush);
            }
            else
            {
                Part("Request to ", mono, badBrush);
                Part(line.Host, monoBold, badBrush);
                Part(" timed out.", mono, badBrush);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

// Cross-fades a window from its old look to its new one: a borderless snapshot of the client
// area sits over the window and fades out while the real controls repaint underneath.
internal static class CrossFade
{
    internal static void Run(Form window, Action change)
    {
        if (Motion.Disabled || !window.IsHandleCreated || !window.Visible ||
            window.WindowState == FormWindowState.Minimized || window.ClientSize.Width < 2 || window.ClientSize.Height < 2)
        {
            change();
            return;
        }
        Rectangle area = window.RectangleToScreen(window.ClientRectangle);
        Bitmap snapshot;
        try
        {
            snapshot = new Bitmap(area.Width, area.Height);
            using var g = Graphics.FromImage(snapshot);
            g.CopyFromScreen(area.Location, Point.Empty, area.Size);
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or ArgumentException or ExternalException)
        {
            change();
            return;
        }
        var veil = new Form
        {
            FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
            Bounds = area, BackgroundImage = snapshot, BackgroundImageLayout = ImageLayout.None, Opacity = 1,
            AutoScaleMode = AutoScaleMode.None
        };
        veil.Show(window);
        veil.Update();
        window.SuspendLayout();
        try { change(); }
        finally { window.ResumeLayout(true); }
        window.Refresh();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var timer = new System.Windows.Forms.Timer { Interval = Motion.FrameMilliseconds };
        timer.Tick += (_, _) =>
        {
            float t = (float)(clock.Elapsed.TotalSeconds / .28);
            if (t >= 1 || veil.IsDisposed)
            {
                timer.Stop();
                timer.Dispose();
                if (!veil.IsDisposed) veil.Dispose();
                snapshot.Dispose();
                return;
            }
            veil.Opacity = 1 - Motion.SmoothStep(t);
        };
        timer.Start();
    }
}
