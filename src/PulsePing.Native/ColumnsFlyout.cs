using System.Drawing.Drawing2D;

namespace PulsePingNative;

// The layouts the dashboard offers: 1 to 4 columns, or every monitor in one row.
internal readonly record struct LayoutChoice(int Columns, bool SideBySide, string Name);

// Draws a tiny picture of a dashboard layout: a grid of rounded cards.
internal static class LayoutGlyph
{
    // Pictures six monitors in the layout so every option looks different.
    public static void Draw(Graphics g, RectangleF area, LayoutChoice choice, Color card, float radius)
    {
        const int cards = 6;
        int columns = choice.SideBySide ? cards : choice.Columns;
        int rows = Math.Min(3, (cards + columns - 1) / columns);
        int shown = Math.Min(cards, rows * columns);
        float gap = Math.Max(1.5f, area.Width / 22f);
        float w = (area.Width - gap * (columns - 1)) / columns;
        float h = (area.Height - gap * (rows - 1)) / rows;
        using var brush = new SolidBrush(card);
        for (int index = 0; index < shown; index++)
        {
            int row = index / columns, column = index % columns;
            var cell = new RectangleF(area.X + column * (w + gap), area.Y + row * (h + gap), w, h);
            using var path = DrawingTools.Rounded(cell, Math.Min(radius, Math.Min(w, h) / 3));
            g.FillPath(brush, path);
        }
    }
}

// Hover flyout under the toolbar's Columns button: a thumbnail of each layout, the current one
// highlighted. It is a per-pixel-alpha layered window, so the panel has a smooth rounded edge, a
// hairline border and a soft glow instead of the old square drop shadow. It eases in (fade, slight
// scale and slide), never takes focus from the window, and the cards keep updating underneath.
internal sealed class ColumnsFlyout : Form
{
    public static readonly LayoutChoice[] Choices =
    [
        new(1, false, "1 column"), new(2, false, "2 columns"), new(3, false, "3 columns"),
        new(4, false, "4 columns"), new(0, true, "One row")
    ];

    private const int TileW = 74, TileH = 66, Pad = 8, Gap = 6, Glow = 16, Radius = 11;
    private const double OpenSeconds = .16, CloseSeconds = .12;
    private readonly AppTheme _theme;
    private readonly LayoutChoice _current;
    private readonly Action<LayoutChoice> _choose;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = Motion.FrameMilliseconds };
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private readonly Func<Rectangle> _ownerBounds;
    private readonly float[] _hot = new float[Choices.Length];
    private double _outsideSince = -1, _closeStart = -1, _lastTick;
    private int _hover = -1;
    private bool _closing;
    private float _shown = -1;
    private readonly Size _panel;

    public ColumnsFlyout(AppTheme theme, LayoutChoice current, Action<LayoutChoice> choose, Func<Rectangle> ownerBounds, float scale)
    {
        _theme = theme;
        _current = current;
        _choose = choose;
        _ownerBounds = ownerBounds;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        Scale = scale;
        _panel = new Size((int)Math.Round((Pad * 2 + Choices.Length * TileW + (Choices.Length - 1) * Gap) * scale),
            (int)Math.Round((Pad * 2 + TileH) * scale));
        int glow = G;
        Size = new Size(_panel.Width + 2 * glow, _panel.Height + 2 * glow);
        AccessibleName = "Column layouts";
        _timer.Tick += (_, _) => Animate();
    }

    private new float Scale { get; }
    private int G => (int)Math.Round(Glow * Scale);

    // Where the visible panel sits on screen; the window itself is larger by the glow margin.
    internal Rectangle PanelBounds => new(Left + G, Top + G, _panel.Width, _panel.Height);

    // Places the panel's top-left corner (not the glow) at a screen point.
    internal void PlacePanel(Point topLeft) => Location = new Point(topLeft.X - G, topLeft.Y - G);

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= 0x08000000 | 0x80 | 0x80000; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_LAYERED
            return parameters;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Render();
        _timer.Start();
    }

    // The glow is decoration: the pointer passes through it to the toolbar underneath.
    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x84, HTTRANSPARENT = -1;
        if (m.Msg == WM_NCHITTEST)
        {
            var point = new Point(unchecked((short)(long)m.LParam), unchecked((short)((long)m.LParam >> 16)));
            if (!PanelBounds.Contains(point)) { m.Result = HTTRANSPARENT; return; }
        }
        base.WndProc(ref m);
    }

    private RectangleF Tile(int index) =>
        new((Pad + index * (TileW + Gap)) * Scale, Pad * Scale, TileW * Scale, TileH * Scale);

    private void Animate()
    {
        double now = _clock.Elapsed.TotalSeconds, dt = now - _lastTick;
        _lastTick = now;
        bool still = true;
        float shown;
        if (Motion.Disabled) shown = _closing ? 0 : 1;
        else if (_closing) shown = 1 - Motion.SmoothStep((float)((now - _closeStart) / CloseSeconds));
        else shown = Motion.EaseOutCubic((float)(now / OpenSeconds));
        if (Math.Abs(shown - _shown) > .001f) still = false;
        _shown = shown;
        for (int i = 0; i < _hot.Length; i++)
        {
            float target = i == _hover ? 1 : 0;
            float next = Motion.Disabled ? target : Motion.Approach(_hot[i], target, dt, .05);
            if (Math.Abs(next - target) < .01f) next = target;
            if (next != _hot[i]) { _hot[i] = next; still = false; }
        }
        // Close only once the pointer has stayed outside the button, the panel and a margin around
        // them for a moment, so a quick or diagonal move from the icon to a thumbnail never loses it.
        if (!_closing)
        {
            Rectangle zone = Rectangle.Union(_ownerBounds(), PanelBounds);
            zone.Inflate((int)(6 * Scale), (int)(6 * Scale));
            if (zone.Contains(Cursor.Position)) _outsideSince = -1;
            else if (_outsideSince < 0) _outsideSince = now;
            else if (now - _outsideSince >= .3) BeginClose();
        }
        if (_closing && shown <= 0) { _timer.Stop(); Close(); return; }
        if (!still) Render();
    }

    internal void BeginClose()
    {
        if (_closing) return;
        _closing = true;
        _closeStart = _clock.Elapsed.TotalSeconds;
        if (Motion.Disabled) Close();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var p = new PointF(e.X - G, e.Y - G);
        int hover = Enumerable.Range(0, Choices.Length).FirstOrDefault(i => Tile(i).Contains(p), -1);
        if (hover == _hover) return;
        _hover = hover;
        Cursor = hover >= 0 ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = -1; }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _hover < 0) return;
        var choice = Choices[_hover];
        BeginClose();
        _choose(choice);
    }

    private void Render()
    {
        if (!IsHandleCreated || Width < 2 || Height < 2) return;
        float shown = Math.Clamp(_shown < 0 ? 0 : _shown, 0, 1);
        using var bitmap = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            // Ease in from 96 % and 4 px up, scaled about the top edge under the button.
            float k = .96f + .04f * shown;
            g.TranslateTransform(G + _panel.Width / 2f, G - 4 * Scale * (1 - shown));
            g.ScaleTransform(k, k);
            g.TranslateTransform(-_panel.Width / 2f, 0);
            DrawPanel(g);
        }
        Push(bitmap, (byte)Math.Round(255 * shown));
    }

    private void DrawPanel(Graphics g)
    {
        var panel = new RectangleF(0, 0, _panel.Width, _panel.Height);
        float radius = Radius * Scale;
        bool dark = _theme.IsDark;
        // A soft glow: wide, faint rings fading out from the panel edge.
        Color glowTone = DrawingTools.Mix(_theme.Accent, dark ? Color.Black : _theme.Foreground, dark ? .1f : .55f);
        int steps = 12;
        for (int i = steps; i >= 1; i--)
        {
            float spread = i * Glow * Scale / steps;
            float t = 1 - (float)i / steps;
            int alpha = (int)((dark ? 20 : 16) * t * t);
            if (alpha <= 0) continue;
            using var ring = DrawingTools.Rounded(RectangleF.Inflate(panel, spread, spread), radius + spread);
            using var brush = new SolidBrush(Color.FromArgb(alpha, glowTone));
            g.FillPath(brush, ring);
        }
        using (var body = DrawingTools.Rounded(panel, radius))
        {
            using var fill = new SolidBrush(_theme.Card);
            g.FillPath(fill, body);
            using var hairline = new Pen(DrawingTools.Mix(_theme.Card, _theme.Accent, dark ? .28f : .2f), Math.Max(1f, Scale * .75f));
            g.DrawPath(hairline, body);
        }

        using var font = Typography.Interface(8f);
        using var bold = Typography.Interface(8f, FontStyle.Bold);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        for (int i = 0; i < Choices.Length; i++)
        {
            var choice = Choices[i];
            var tile = Tile(i);
            bool current = choice == _current;
            float hot = _hot[i];
            using (var path = DrawingTools.Rounded(RectangleF.Inflate(tile, -.5f, -.5f), 8 * Scale))
            {
                float tint = current ? .14f + .04f * hot : .08f * hot;
                if (tint > 0)
                {
                    using var brush = new SolidBrush(DrawingTools.Mix(_theme.Card, _theme.Accent, tint));
                    g.FillPath(brush, path);
                }
                if (current)
                {
                    using var pen = new Pen(Color.FromArgb(220, _theme.Accent), Math.Max(1.2f, 1.4f * Scale));
                    g.DrawPath(pen, path);
                }
                else if (hot > 0)
                {
                    using var pen = new Pen(Color.FromArgb((int)(110 * hot), _theme.Accent), Math.Max(1f, Scale));
                    g.DrawPath(pen, path);
                }
            }
            var picture = new RectangleF(tile.X + 12 * Scale, tile.Y + 9 * Scale, tile.Width - 24 * Scale, 30 * Scale);
            Color idle = DrawingTools.Mix(_theme.Card, _theme.Muted, .4f), lit = DrawingTools.Mix(_theme.Card, _theme.Accent, .6f);
            LayoutGlyph.Draw(g, picture, choice, current ? lit : DrawingTools.Mix(idle, lit, hot), 3 * Scale);
            var label = new RectangleF(tile.X, tile.Y + 44 * Scale, tile.Width, 16 * Scale);
            using var text = new SolidBrush(current ? _theme.Accent : _theme.Foreground);
            g.DrawString(choice.Name, current ? bold : font, text, label, center);
        }
    }

    private void Push(Bitmap bitmap, byte opacity)
    {
        IntPtr screen = GetDC(IntPtr.Zero), memory = CreateCompatibleDC(screen);
        IntPtr hBitmap = bitmap.GetHbitmap(Color.FromArgb(0)), old = SelectObject(memory, hBitmap);
        try
        {
            var size = new SIZE { cx = bitmap.Width, cy = bitmap.Height };
            var source = new POINT();
            var top = new POINT { x = Left, y = Top };
            var blend = new BLENDFUNCTION { BlendOp = 0, SourceConstantAlpha = opacity, AlphaFormat = 1 };
            UpdateLayeredWindow(Handle, screen, ref top, ref size, memory, ref source, 0, ref blend, 2);
        }
        finally
        {
            SelectObject(memory, old);
            DeleteObject(hBitmap);
            DeleteDC(memory);
            ReleaseDC(IntPtr.Zero, screen);
        }
    }

    protected override void OnPaint(PaintEventArgs e) { }
    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct POINT { public int x, y; }
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct SIZE { public int cx, cy; }
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)]
    private struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hDC);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);
}
