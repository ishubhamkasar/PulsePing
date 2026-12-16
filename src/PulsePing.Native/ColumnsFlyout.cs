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
// highlighted. It appears at once with a short fade, follows the pointer, and never takes focus
// from the window, so the cards keep updating underneath.
internal sealed class ColumnsFlyout : Form
{
    public static readonly LayoutChoice[] Choices =
    [
        new(1, false, "1 column"), new(2, false, "2 columns"), new(3, false, "3 columns"),
        new(4, false, "4 columns"), new(0, true, "One row")
    ];

    private const int TileW = 74, TileH = 66, Pad = 8, Gap = 6;
    private readonly AppTheme _theme;
    private readonly LayoutChoice _current;
    private readonly Action<LayoutChoice> _choose;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = Motion.FrameMilliseconds };
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private readonly Func<Rectangle> _ownerBounds;
    private double _outsideSince = -1;
    private int _hover = -1;
    private bool _closing;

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
        BackColor = theme.Card;
        DoubleBuffered = true;
        Opacity = 0;
        KeyPreview = true;
        Scale = scale;
        Size = new Size((int)Math.Round((Pad * 2 + Choices.Length * TileW + (Choices.Length - 1) * Gap) * scale),
            (int)Math.Round((Pad * 2 + TileH) * scale));
        AccessibleName = "Column layouts";
        _timer.Tick += (_, _) => Animate();
        _timer.Start();
    }

    private new float Scale { get; }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= 0x08000000 | 0x80; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
            parameters.ClassStyle |= 0x20000; // CS_DROPSHADOW
            return parameters;
        }
    }

    private RectangleF Tile(int index) =>
        new((Pad + index * (TileW + Gap)) * Scale, Pad * Scale, TileW * Scale, TileH * Scale);

    private void Animate()
    {
        double t = _clock.Elapsed.TotalSeconds / (!Motion.Disabled ? .12 : .001);
        if (!_closing) Opacity = Math.Min(1, t);
        // Close only once the pointer has stayed outside the button, the flyout and the strip between
        // them for a moment, so a quick or diagonal move from the icon to a thumbnail never loses it.
        if (!_closing)
        {
            Rectangle owner = _ownerBounds();
            Rectangle zone = Rectangle.Union(owner, Bounds);
            zone.Inflate((int)(6 * Scale), (int)(6 * Scale));
            double now = _clock.Elapsed.TotalSeconds;
            if (zone.Contains(Cursor.Position)) _outsideSince = -1;
            else if (_outsideSince < 0) _outsideSince = now;
            else if (now - _outsideSince >= .3) BeginClose();
        }
        if (_closing)
        {
            Opacity = Math.Max(0, Opacity - .2);
            if (Opacity <= 0) Close();
        }
    }

    internal void BeginClose() { if (!_closing) { _closing = true; if (Motion.Disabled) Close(); } }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hover = Enumerable.Range(0, Choices.Length).FirstOrDefault(i => Tile(i).Contains(e.Location), -1);
        if (hover == _hover) return;
        _hover = hover;
        Cursor = hover >= 0 ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = -1; Invalidate(); }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _hover < 0) return;
        var choice = Choices[_hover];
        BeginClose();
        _choose(choice);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(_theme.Card);
        using (var border = new Pen(_theme.Border)) g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        using var font = Typography.Interface(8f);
        using var bold = Typography.Interface(8f, FontStyle.Bold);
        for (int i = 0; i < Choices.Length; i++)
        {
            var choice = Choices[i];
            var tile = Tile(i);
            bool current = choice == _current;
            bool hot = i == _hover;
            using (var path = DrawingTools.Rounded(tile, 7 * Scale))
            {
                Color fill = current ? DrawingTools.Mix(_theme.Card, _theme.Accent, .14f)
                    : hot ? DrawingTools.Mix(_theme.Card, _theme.Accent, .07f) : _theme.Card;
                using var brush = new SolidBrush(fill);
                g.FillPath(brush, path);
                if (current || hot)
                {
                    using var pen = new Pen(current ? _theme.Accent : DrawingTools.Mix(_theme.Card, _theme.Accent, .45f), Math.Max(1, 1.3f * Scale));
                    g.DrawPath(pen, path);
                }
            }
            var picture = new RectangleF(tile.X + 12 * Scale, tile.Y + 9 * Scale, tile.Width - 24 * Scale, 30 * Scale);
            Color card = current || hot ? DrawingTools.Mix(_theme.Card, _theme.Accent, .55f) : DrawingTools.Mix(_theme.Card, _theme.Muted, .4f);
            LayoutGlyph.Draw(g, picture, choice, card, 3 * Scale);
            var label = new Rectangle((int)tile.X, (int)(tile.Y + 44 * Scale), (int)tile.Width, (int)(16 * Scale));
            TextRenderer.DrawText(g, choice.Name, current ? bold : font, label, current ? _theme.Accent : _theme.Foreground,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _timer.Dispose(); }
        base.Dispose(disposing);
    }
}
