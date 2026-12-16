using System.Drawing.Drawing2D;

namespace PulsePingNative;

// Shared visual pieces for menus and tool windows: a titled header, a rounded input frame,
// and a themed menu renderer with Windows icon-font glyphs.

// One motion vocabulary for the whole app: shared durations and easing curves, so hover,
// status and toast transitions feel like one system instead of a set of unrelated timers.
internal static class Motion
{
    public const double HoverSeconds = .12;
    public const double PressSeconds = .08;
    public const double StatusFadeSeconds = .35;
    public const double ResponseSeconds = .72;
    public const double ToastInSeconds = .22;
    public const double ToastOutSeconds = .18;
    public const int FrameMilliseconds = 15;

    public static float SmoothStep(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    public static float EaseOutCubic(float t)
    {
        t = Math.Clamp(t, 0, 1);
        float inverse = 1 - t;
        return 1 - inverse * inverse * inverse;
    }

    // Frame-rate independent smoothing: the same feel whether a tick lands after 10 or 30 ms.
    public static float Approach(float current, float target, double elapsedSeconds, double timeConstant)
    {
        float blend = (float)(1 - Math.Exp(-Math.Max(0, elapsedSeconds) / Math.Max(.001, timeConstant)));
        return current + (target - current) * blend;
    }

    public static bool Disabled => !SystemInformation.UIEffectsEnabled;

    // Windows rounds UI timers to its ~15.6 ms system tick, which caps motion near 32-64 fps and
    // makes frames uneven. While something is actually animating we ask for 1 ms timer
    // resolution, and give it back as soon as the last animation stops.
    private static readonly HashSet<object> FineTimerUsers = new(ReferenceEqualityComparer.Instance);
    public static void UseFineTimer(object owner, bool active)
    {
        bool changed = active ? FineTimerUsers.Add(owner) : FineTimerUsers.Remove(owner);
        if (!changed) return;
        try
        {
            if (active && FineTimerUsers.Count == 1) _ = timeBeginPeriod(1);
            else if (!active && FineTimerUsers.Count == 0) _ = timeEndPeriod(1);
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    [System.Runtime.InteropServices.DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint period);
    [System.Runtime.InteropServices.DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint period);
}

// Drives short hover and press transitions for many small controls from a single UI timer.
// A control registers while it is moving toward its target and drops out when it arrives,
// so an idle window runs no timer at all.
internal static class HoverAnimator
{
    private static readonly System.Windows.Forms.Timer Timer = new() { Interval = Motion.FrameMilliseconds };
    private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
    private static readonly List<IHoverAnimated> Active = [];
    private static double _last;

    static HoverAnimator() => Timer.Tick += (_, _) => Step();

    internal interface IHoverAnimated
    {
        // Advances by the elapsed time; returns true while still animating.
        bool Advance(double elapsedSeconds);
        bool IsDisposed { get; }
    }

    public static void Start(IHoverAnimated item)
    {
        if (!Active.Contains(item)) Active.Add(item);
        if (Timer.Enabled) return;
        _last = Clock.Elapsed.TotalSeconds;
        Timer.Start();
    }

    private static void Step()
    {
        double now = Clock.Elapsed.TotalSeconds;
        double elapsed = Math.Min(.1, now - _last);
        _last = now;
        for (int index = Active.Count - 1; index >= 0; index--)
        {
            var item = Active[index];
            if (item.IsDisposed || !item.Advance(elapsed)) Active.RemoveAt(index);
        }
        if (Active.Count == 0) Timer.Stop();
    }

    // Moves a 0..1 value toward its target at a constant rate over the given duration.
    public static float Toward(float value, float target, double elapsed, double duration)
    {
        if (Motion.Disabled || duration <= 0) return target;
        float step = (float)(elapsed / duration);
        return value < target ? Math.Min(target, value + step) : Math.Max(target, value - step);
    }
}

internal sealed class DialogHeader : Control
{
    private readonly AppTheme _theme;
    private readonly string _glyph, _title, _subtitle;

    internal DialogHeader(AppTheme theme, string glyph, string title, string subtitle)
    {
        _theme = theme;
        _glyph = glyph;
        _title = title;
        _subtitle = subtitle;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        AccessibleName = title;
        AccessibleDescription = subtitle;
        TabStop = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor == Color.Empty ? _theme.Background : BackColor);
        g.ScaleTransform(DeviceDpi / 96f, DeviceDpi / 96f);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        float width = Width * 96f / DeviceDpi;
        var tile = new RectangleF(3, 10, 40, 40);
        using (var path = DrawingTools.Rounded(tile, 10))
        using (var fill = new SolidBrush(DrawingTools.Mix(_theme.Background, _theme.Accent, .14f)))
            g.FillPath(fill, path);
        if (CardActionButton.IconFontFamily is string family)
        {
            using var icon = new Font(family, 18, GraphicsUnit.Pixel);
            using var accent = new SolidBrush(_theme.Accent);
            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(_glyph, icon, accent, tile, center);
        }
        using var title = new Font("Segoe UI Variable Display", 14f * 96f / 72f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var subtitle = new Font("Segoe UI Variable Text", 9.5f * 96f / 72f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var foreground = new SolidBrush(_theme.Foreground);
        using var muted = new SolidBrush(_theme.Muted);
        using var noWrap = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        g.DrawString(_title, title, foreground, new RectangleF(54, 9, Math.Max(1, width - 58), 26), noWrap);
        g.DrawString(_subtitle, subtitle, muted, new RectangleF(55, 34, Math.Max(1, width - 60), 20), noWrap);
    }
}

// A text box drawn inside a rounded, themed frame that highlights on focus.
internal sealed class InputShell : Panel
{
    private readonly AppTheme _theme;
    internal TextBox Box { get; }

    internal InputShell(AppTheme theme, TextBox box)
    {
        _theme = theme;
        Box = box;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = theme.Input;
        Padding = new Padding(9, 6, 9, 3);
        box.BorderStyle = BorderStyle.None;
        box.BackColor = theme.Input;
        box.ForeColor = theme.Foreground;
        box.Dock = DockStyle.Fill;
        box.GotFocus += (_, _) => Invalidate();
        box.LostFocus += (_, _) => Invalidate();
        Controls.Add(box);
        Height = 30;
        MinimumSize = new Size(60, 28);
        Cursor = Cursors.IBeam;
        Click += (_, _) => box.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Color parent = Parent?.BackColor ?? _theme.Background;
        g.Clear(parent);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float scale = DeviceDpi / 96f;
        var rect = new RectangleF(.5f, .5f, Width - 1.5f, Height - 1.5f);
        using var path = DrawingTools.Rounded(rect, 7 * scale);
        using var fill = new SolidBrush(_theme.Input);
        g.FillPath(fill, path);
        bool focused = Box.Focused;
        using var edge = new Pen(focused ? _theme.Accent : _theme.Border, focused ? 1.6f * scale : 1f * scale);
        g.DrawPath(edge, path);
    }
}

internal static class MenuGlyphs
{
    // Renders an icon-font glyph into a small bitmap for menu items.
    internal static Image? Render(string glyph, Color color, int dpi)
    {
        if (CardActionButton.IconFontFamily is not string family) return null;
        int size = (int)Math.Round(16 * dpi / 96f);
        var bitmap = new Bitmap(size, size);
        using var g = Graphics.FromImage(bitmap);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var font = new Font(family, 12.5f * dpi / 96f, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(glyph, font, brush, new RectangleF(0, 0, size, size), center);
        return bitmap;
    }

    // Popup chrome for every menu: no old square drop shadow, Windows 11 rounded corners with a
    // faint accent hairline (DWM draws it anti-aliased, with its own soft shadow), and a short fade-in.
    private static void Modernize(ToolStripDropDown menu, AppTheme theme)
    {
        menu.DropShadowEnabled = false;
        menu.HandleCreated += (_, _) => Round(menu, theme);
        if (menu.IsHandleCreated) Round(menu, theme);
        menu.Opening += (_, _) => { if (!Motion.Disabled) menu.Opacity = 0; };
        menu.Opened += (_, _) =>
        {
            if (Motion.Disabled) { menu.Opacity = 1; return; }
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var timer = new System.Windows.Forms.Timer { Interval = Motion.FrameMilliseconds };
            timer.Tick += (_, _) =>
            {
                float t = Motion.EaseOutCubic((float)(clock.Elapsed.TotalSeconds / .14));
                if (!menu.IsDisposed) menu.Opacity = t;
                if (t >= 1 || menu.IsDisposed) { timer.Stop(); timer.Dispose(); }
            };
            timer.Start();
        };
    }

    private static void Round(ToolStripDropDown menu, AppTheme theme)
    {
        try
        {
            int round = 2; // DWMWCP_ROUND
            Rounded = DwmSetWindowAttribute(menu.Handle, 33, ref round, sizeof(int)) == 0;
            Color tint = DrawingTools.Mix(theme.Card, theme.Accent, theme.IsDark ? .32f : .22f);
            int colorRef = tint.R | tint.G << 8 | tint.B << 16;
            _ = DwmSetWindowAttribute(menu.Handle, 34, ref colorRef, sizeof(int)); // DWMWA_BORDER_COLOR
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    // True once Windows has rounded a menu (Windows 11); the renderer then leaves the border to DWM.
    internal static bool Rounded { get; private set; }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int valueSize);

    // The menu has no window yet, so its DeviceDpi can still read 96; use the screen DPI instead.
    private static float MenuScale(ToolStrip menu)
    {
        if (menu.IsHandleCreated) return menu.DeviceDpi / 96f;
        using var screen = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Max(menu.DeviceDpi, screen.DpiX) / 96f;
    }

    internal static void Style(ContextMenuStrip menu, AppTheme theme)
    {
        if (SystemInformation.HighContrast) return;
        menu.Renderer = new FluentMenuRenderer(theme);
        menu.BackColor = theme.Card;
        menu.ForeColor = theme.Foreground;
        float ui = MenuScale(menu);
        menu.Padding = new Padding((int)(4 * ui), (int)(6 * ui), (int)(4 * ui), (int)(6 * ui));
        menu.ShowImageMargin = true;
        Modernize(menu, theme);
        // ToolStripDropDownMenu rewrites its own Padding for the image margin, so breathing room above
        // the first and below the last item comes from their margins.
        if (menu.Items.Count > 0)
        {
            menu.Items[0].Margin = new Padding(0, (int)(4 * ui), 0, 0);
            var last = menu.Items[^1];
            last.Margin = new Padding(0, last == menu.Items[0] ? (int)(4 * ui) : 0, 0, (int)(4 * ui));
        }
        foreach (ToolStripItem item in menu.Items)
        {
            item.ForeColor = item.Enabled ? theme.Foreground : theme.Muted;
            if (item is ToolStripMenuItem menuItem)
            {
                menuItem.Padding = new Padding((int)(4 * ui), (int)(4 * ui), (int)(12 * ui), (int)(4 * ui));
                if (menuItem.HasDropDownItems && menuItem.DropDown is ToolStripDropDownMenu sub) { sub.Renderer = menu.Renderer; Modernize(sub, theme); }
                if (menuItem.Tag is string glyph)
                    menuItem.Image = Render(glyph, item.Enabled ? DrawingTools.Mix(theme.Foreground, theme.Muted, .35f) : theme.Muted, menu.DeviceDpi);
            }
        }
    }
}

internal sealed class FluentMenuRenderer : ToolStripProfessionalRenderer
{
    private readonly AppTheme _theme;

    internal FluentMenuRenderer(AppTheme theme) : base(new FluentColors(theme))
    {
        _theme = theme;
        RoundedEdges = true;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var fill = new SolidBrush(_theme.Card);
        e.Graphics.FillRectangle(fill, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        if (MenuGlyphs.Rounded && e.ToolStrip is ToolStripDropDown) return;
        using var pen = new Pen(_theme.Border);
        var bounds = e.ToolStrip.ClientRectangle;
        e.Graphics.DrawRectangle(pen, 0, 0, bounds.Width - 1, bounds.Height - 1);
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float scale = (e.ToolStrip?.DeviceDpi ?? 96) / 96f;
        var rect = new RectangleF(4 * scale, 1, e.Item.Width - 8 * scale, e.Item.Height - 2);
        using var path = DrawingTools.Rounded(rect, 6 * scale);
        using var fill = new SolidBrush(DrawingTools.Mix(_theme.Card, _theme.Accent, .12f));
        g.FillPath(fill, path);
        using var marker = new SolidBrush(_theme.Accent);
        using var bar = DrawingTools.Rounded(new RectangleF(rect.X, rect.Y + rect.Height * .28f, 3 * scale, rect.Height * .44f), 1.5f * scale);
        g.FillPath(marker, bar);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        float scale = (e.ToolStrip?.DeviceDpi ?? 96) / 96f;
        int y = e.Item.Height / 2;
        using var pen = new Pen(_theme.Separator);
        e.Graphics.DrawLine(pen, 12 * scale, y, e.Item.Width - 12 * scale, y);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = e.Item?.Enabled == false ? _theme.Muted : DrawingTools.Mix(_theme.Foreground, _theme.Muted, .4f);
        base.OnRenderArrow(e);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? _theme.Foreground : _theme.Muted;
        base.OnRenderItemText(e);
    }

    // Checked items with their own glyph: a soft rounded accent tile behind the glyph, never the
    // square blue check background of the stock renderer.
    protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
    {
        if (e.Image is null) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = e.ImageRectangle;
        r.Offset((int)(4 * (e.ToolStrip?.DeviceDpi ?? 96) / 96f), 0);
        if (e.Item is ToolStripMenuItem { Checked: true })
        {
            float scale = (e.ToolStrip?.DeviceDpi ?? 96) / 96f;
            var tile = RectangleF.Inflate(r, 3 * scale, 3 * scale);
            using var fill = new SolidBrush(DrawingTools.Mix(_theme.Card, _theme.Accent, _theme.IsDark ? .26f : .16f));
            using var path = DrawingTools.Rounded(tile, 5 * scale);
            g.FillPath(fill, path);
            using var ring = new Pen(Color.FromArgb(150, _theme.Accent), Math.Max(1f, scale));
            g.DrawPath(ring, path);
        }
        g.DrawImage(e.Image, r);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = e.ImageRectangle;
        r.Offset((int)(4 * (e.ToolStrip?.DeviceDpi ?? 96) / 96f), 0);
        // A checked item with its own glyph draws its tile in OnRenderItemImage.
        if (e.Item is ToolStripMenuItem { Image: not null }) return;
        using var fill = new SolidBrush(DrawingTools.Mix(_theme.Card, _theme.Accent, .16f));
        using var path = DrawingTools.Rounded(new RectangleF(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), 4);
        g.FillPath(fill, path);
        // Items with their own glyph (Light/Dark theme) show the selection as a tinted tile behind it.
        if (e.Item is ToolStripMenuItem { Image: not null }) return;
        float scale = (e.ToolStrip?.DeviceDpi ?? 96) / 96f;
        using var pen = new Pen(_theme.Accent, 1.8f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, u = r.Width / 16f;
        g.DrawLines(pen, [new PointF(cx - 4 * u, cy), new PointF(cx - 1 * u, cy + 3 * u), new PointF(cx + 5 * u, cy - 4 * u)]);
    }

    private sealed class FluentColors(AppTheme theme) : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => theme.Card;
        public override Color ImageMarginGradientBegin => theme.Card;
        public override Color ImageMarginGradientMiddle => theme.Card;
        public override Color ImageMarginGradientEnd => theme.Card;
        public override Color MenuBorder => theme.Border;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => DrawingTools.Mix(theme.Card, theme.Accent, .12f);
        public override Color SeparatorDark => theme.Separator;
        public override Color SeparatorLight => theme.Separator;
    }
}

internal interface IFrameAnimated
{
    bool IsAnimating { get; }
    bool IsDisposed { get; }
    void AnimationFrame();
}

// A steady ~60 fps frame source for the monitor cards. Windows UI timers are low-priority
// messages that land on the 15.6 ms system tick, so motion drifted between 30 and 60 fps.
// A background thread paces frames with a 1 ms timer and posts one frame at a time to the UI
// thread; it parks itself as soon as nothing is animating.
internal static class FrameClock
{
    private const double FrameMs = 1000.0 / 60;
    private static readonly List<IFrameAnimated> Items = [];
    private static readonly ManualResetEventSlim Running = new(false);
    private static SynchronizationContext? _ui;
    private static Thread? _worker;
    private static int _pending;

    public static void Track(IFrameAnimated item) { if (!Items.Contains(item)) Items.Add(item); }
    public static void Untrack(IFrameAnimated item) => Items.Remove(item);

    public static void Wake()
    {
        if (SynchronizationContext.Current is not WindowsFormsSynchronizationContext context) return;
        _ui ??= context;
        if (Running.IsSet) return;
        Motion.UseFineTimer(typeof(FrameClock), true);
        Running.Set();
        if (_worker is not null) return;
        _worker = new Thread(Loop) { IsBackground = true, Name = "Netping frame clock", Priority = ThreadPriority.AboveNormal };
        _worker.Start();
    }

    private static void Loop()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        double next = 0;
        while (true)
        {
            Running.Wait();
            while (clock.Elapsed.TotalMilliseconds < next) Thread.Sleep(1);
            double now = clock.Elapsed.TotalMilliseconds;
            // Stay on the frame grid, but never try to catch up on frames already missed.
            next = Math.Max(next + FrameMs, now + FrameMs * .5);
            if (Interlocked.Exchange(ref _pending, 1) == 0)
                _ui?.Post(static _ => Frame(), null);
        }
    }

    private static void Frame()
    {
        Volatile.Write(ref _pending, 0);
        bool any = false;
        foreach (var item in Items.ToArray())
        {
            if (item.IsDisposed) { Items.Remove(item); continue; }
            if (!item.IsAnimating) continue;
            item.AnimationFrame();
            any |= item.IsAnimating;
        }
        if (any) return;
        Running.Reset();
        Motion.UseFineTimer(typeof(FrameClock), false);
    }
}
