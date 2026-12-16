namespace PulsePingNative;

// Covers the native vertical scrollbar in dark mode while the panel retains its scroll range.
internal sealed class DashboardScrollBar : Control
{
    private readonly Panel _panel;
    private int? _dragOffset;
    private bool _hovered;

    protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

    internal DashboardScrollBar(Panel panel)
    {
        _panel = panel;
        TabStop = false;
        Visible = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    private int TrackLength => Height;
    private int CrossLength => Width;
    private int ViewportLength => _panel.ClientSize.Height;
    private int ContentLength => _panel.DisplayRectangle.Height;
    private int Offset => -_panel.AutoScrollPosition.Y;
    private int MaximumOffset => Math.Max(0, ContentLength - ViewportLength);
    private int ThumbLength => Math.Min(TrackLength, Math.Max(24,
        (int)Math.Round(TrackLength * (double)ViewportLength / Math.Max(1, ContentLength))));
    private int ThumbStart => Math.Clamp((int)Math.Round(
        (TrackLength - ThumbLength) * (double)Offset / Math.Max(1, MaximumOffset)), 0, TrackLength - ThumbLength);
    private int PointerPosition(MouseEventArgs e) => e.Y;

    private Rectangle Thumb
    {
        get
        {
            int inset = Math.Max(2, CrossLength / 4);
            int thickness = Math.Max(1, CrossLength - 2 * inset);
            return new Rectangle(inset, ThumbStart, thickness, ThumbLength);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        var thumb = Thumb;
        if (thumb.Height <= 0 || thumb.Width <= 0) return;
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        // The thumb widens and brightens under the pointer, like the Windows 11 overlay scrollbar.
        if (!_hovered && !_dragOffset.HasValue) thumb = Rectangle.Inflate(thumb, -Math.Max(0, thumb.Width / 4), 0);
        if (thumb.Width <= 0) return;
        using var path = DrawingTools.Rounded(thumb, Math.Min(thumb.Width, thumb.Height) / 2f);
        using var fill = new SolidBrush(_dragOffset.HasValue ? ControlPaint.Light(ForeColor) : _hovered ? DrawingTools.Mix(ForeColor, Color.White, .18f) : ForeColor);
        e.Graphics.FillPath(fill, path);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        int position = PointerPosition(e);
        int start = ThumbStart;
        if (position >= start && position < start + ThumbLength)
        {
            _dragOffset = position - start;
            Capture = true;
            Invalidate();
        }
        else
            ScrollTo(Offset + (position < start ? -1 : 1) * ViewportLength);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int travel = TrackLength - ThumbLength;
        if (_dragOffset is int dragOffset && travel > 0)
            ScrollTo((int)Math.Round((PointerPosition(e) - dragOffset) * (double)MaximumOffset / travel));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left) Capture = false;
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (Capture) return;
        _dragOffset = null;
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e) =>
        ScrollTo(Offset - e.Delta * Math.Max(1, SystemInformation.MouseWheelScrollLines) / 3);

    private void ScrollTo(int offset)
    {
        var position = _panel.AutoScrollPosition;
        int clamped = Math.Clamp(offset, 0, MaximumOffset);
        _panel.AutoScrollPosition = new Point(-position.X, clamped);
        Invalidate();
    }
}
