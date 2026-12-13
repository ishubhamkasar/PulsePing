using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace PulsePingNative;

internal sealed class AboutDialog : Form
{
    internal const string WebsiteUrl = "https://kasarx.i-shubhamkasar.workers.dev/software/netping-pro";

    private readonly AppTheme _theme;
    private readonly AboutHero _hero;
    private readonly SecurityCard _security;
    private readonly CreditsCard _credits;
    private readonly List<FeatureTile> _tiles = [];
    private readonly System.Windows.Forms.Timer _animationTimer = new() { Interval = 16 };
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    public AboutDialog(AppTheme theme, Icon? appIcon)
    {
        _theme = theme;
        SuspendLayout();
        Text = "About Netping Pro";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        Font = Typography.Interface(10f);
        BackColor = theme.Background;
        ForeColor = theme.Foreground;
        ClientSize = new Size(720, 716);
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        if (appIcon is not null) Icon = appIcon;

        // Fixed, non-scrolling layout: banner, feature grid, security, credits, footer.
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5,
            BackColor = theme.Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 176));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 222));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 114));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 122));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        _hero = new AboutHero(theme) { Dock = DockStyle.Fill, Margin = Padding.Empty };
        root.Controls.Add(_hero, 0, 0);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2,
            Margin = new Padding(22, 16, 22, 0), BackColor = theme.Background
        };
        for (int column = 0; column < 3; column++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333f));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        (string Glyph, string Title, string Body)[] features =
        [
            ("\uE9D9", "Live monitoring", "Up to six hosts side by side, probed every second."),
            ("\uE9D2", "Latency history", "Live charts, response logs, averages and packet loss."),
            ("\uE774", "Visual traceroute", "Every router on the path, with names and added delay."),
            ("\uEA8F", "Outage alerts", "Desktop and email alerts when hosts go down or recover."),
            ("\uE718", "Pin and pop out", "Float any monitor in its own window, pinned on top."),
            ("\uE895", "Always up to date", DistributionChannel.AllowsGitHubUpdates
                ? "Checks for a new release each time it starts."
                : "Microsoft Store delivers every update automatically.")
        ];
        for (int i = 0; i < features.Length; i++)
        {
            var tile = new FeatureTile(theme, features[i].Glyph, features[i].Title, features[i].Body, i * .06f)
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(i % 3 == 0 ? 0 : 5, 0, i % 3 == 2 ? 0 : 5, 10)
            };
            _tiles.Add(tile);
            grid.Controls.Add(tile, i % 3, i / 3);
        }
        root.Controls.Add(grid, 0, 1);

        _security = new SecurityCard(theme) { Dock = DockStyle.Fill, Margin = new Padding(22, 2, 22, 10) };
        root.Controls.Add(_security, 0, 2);

        var website = new PillButton
        {
            Text = "Visit website", Glyph = "\uE774", Size = new Size(160, 38), Margin = Padding.Empty,
            Font = Typography.Interface(10f, FontStyle.Bold), FillColor = theme.Accent,
            HoverColor = theme.AccentHover, TextColor = Color.White,
            BackColor = DrawingTools.Mix(theme.Card, theme.Accent, .035f),
            AccessibleName = "Visit the Netping Pro website", AccessibleDescription = WebsiteUrl
        };
        website.Click += (_, _) => OpenWebsite();
        new ToolTip().SetToolTip(website, WebsiteUrl);
        _credits = new CreditsCard(theme, website) { Dock = DockStyle.Fill, Margin = new Padding(22, 0, 22, 0) };
        root.Controls.Add(_credits, 0, 3);

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false,
            Padding = new Padding(0, 14, 22, 0), Margin = Padding.Empty, BackColor = theme.Background
        };
        var close = new PillButton
        {
            Text = "Close", Size = new Size(112, 38), Margin = Padding.Empty,
            Font = Typography.Interface(10f, FontStyle.Bold), FillColor = theme.Card,
            HoverColor = DrawingTools.Mix(theme.Card, theme.Accent, .1f), TextColor = theme.Foreground,
            BackColor = theme.Background, DialogResult = DialogResult.OK
        };
        footer.Controls.Add(close);
        root.Controls.Add(footer, 0, 4);
        AcceptButton = close;
        CancelButton = close;
        ActiveControl = close;

        Shown += (_, _) =>
        {
            _clock.Restart();
            _animationTimer.Start();
        };
        _animationTimer.Tick += (_, _) => Animate();
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(false);
    }

    private void Animate()
    {
        if (!Visible || WindowState == FormWindowState.Minimized) return;
        float t = (float)_clock.Elapsed.TotalSeconds;
        _hero.Time = t;
        _hero.Invalidate();
        _security.Time = t;
        _security.Invalidate();
        _credits.Time = t;
        _credits.Invalidate();
        foreach (var tile in _tiles)
            if (tile.Advance(t)) tile.Invalidate();
    }

    private void OpenWebsite()
    {
        try
        {
            Process.Start(new ProcessStartInfo(WebsiteUrl) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, $"Windows could not open your browser.\n\nVisit {WebsiteUrl}", "Netping Pro",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_theme.Background.GetBrightness() >= .45f || SystemInformation.HighContrast) return;
        int enabled = 1;
        try { _ = DwmSetWindowAttribute(Handle, 20, ref enabled, sizeof(int)); } catch { }
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int valueSize);

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _animationTimer.Stop(); _animationTimer.Dispose(); }
        base.Dispose(disposing);
    }

    // ------------------------------------------------------------------ shared drawing helpers

    private static Font Pixel(string family, float points, FontStyle style = FontStyle.Regular) =>
        new(family, points * 96f / 72f, style, GraphicsUnit.Pixel);

    private static float Smooth(float value)
    {
        value = Math.Clamp(value, 0f, 1f);
        return value * value * (3 - 2 * value);
    }

    private static Color Alpha(Color color, float alpha) =>
        Color.FromArgb((int)Math.Clamp(alpha * 255f, 0, 255), color.R, color.G, color.B);

    // ------------------------------------------------------------------ hero banner

    private sealed class AboutHero : Control
    {
        private readonly AppTheme _theme;
        private readonly Image? _logo;
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public float Time { get; set; }

        public AboutHero(AppTheme theme)
        {
            _theme = theme;
            using var source = typeof(AboutHero).Assembly.GetManifestResourceStream("NetPing.AppLogo.png");
            if (source is not null) { using var image = Image.FromStream(source); _logo = new Bitmap(image); }
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AccessibleRole = AccessibleRole.Graphic;
            AccessibleName = $"Netping Pro, version {UpdateChecker.CurrentVersionText}";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            float scale = DeviceDpi / 96f;
            float w = Width / scale, h = Height / scale;
            if (w < 40 || h < 40) { e.Graphics.Clear(BackColor); return; }
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            Color deep = Color.FromArgb(7, 14, 31);
            using (var back = new LinearGradientBrush(new RectangleF(0, 0, w, h),
                DrawingTools.Mix(deep, _theme.Accent, .16f), DrawingTools.Mix(deep, _theme.Accent, .58f), 18f))
                g.FillRectangle(back, 0, 0, w, h);

            float t = Time;
            var logoCenter = new PointF(86, h / 2f);

            // A slow, soft light drifts across the right of the banner.
            float drift = (float)Math.Sin(t * .35) * 40;
            using (var lightPath = new GraphicsPath())
            {
                lightPath.AddEllipse(w - 330 + drift, -140, 420, 360);
                using var light = new PathGradientBrush(lightPath)
                {
                    CenterColor = Alpha(DrawingTools.Mix(_theme.Accent, Color.White, .35f), .16f),
                    SurroundColors = [Color.FromArgb(0, _theme.Accent)]
                };
                g.FillPath(light, lightPath);
            }

            DrawNetwork(g, w, h, t);

            // Static glow and a single hairline ring frame the logo.
            using (var glowPath = new GraphicsPath())
            {
                glowPath.AddEllipse(logoCenter.X - 110, logoCenter.Y - 110, 220, 220);
                using var glow = new PathGradientBrush(glowPath)
                {
                    CenterColor = Alpha(DrawingTools.Mix(_theme.Accent, Color.White, .2f), .32f),
                    SurroundColors = [Color.FromArgb(0, _theme.Accent)]
                };
                g.FillPath(glow, glowPath);
            }
            float enter = Smooth(t / .5f);
            using (var ring = new Pen(Alpha(Color.White, .14f * enter), 1f))
                g.DrawEllipse(ring, logoCenter.X - 56, logoCenter.Y - 56, 112, 112);

            // Logo fades in with a small settle, then stays still.
            float size = 84 * (.96f + .04f * enter);
            if (_logo is not null)
            {
                using var attributes = new System.Drawing.Imaging.ImageAttributes();
                var matrix = new System.Drawing.Imaging.ColorMatrix { Matrix33 = enter };
                attributes.SetColorMatrix(matrix);
                var dest = Rectangle.Round(new RectangleF(logoCenter.X - size / 2, logoCenter.Y - size / 2, size, size));
                g.DrawImage(_logo, dest, 0, 0, _logo.Width, _logo.Height, GraphicsUnit.Pixel, attributes);
            }
            // Title block fades up once, shortly after the logo.
            float text = Smooth((t - .12f) / .5f);
            float offset = (1 - text) * 8;
            float left = 166;
            using var title = Pixel("Segoe UI Variable Display", 28f, FontStyle.Bold);
            using var tagline = Pixel("Segoe UI Variable Text", 11.5f);
            using var titleBrush = new SolidBrush(Alpha(Color.White, text));
            using var taglineBrush = new SolidBrush(Alpha(Color.FromArgb(214, 228, 250), text * .92f));
            using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.FormatFlags |= StringFormatFlags.NoWrap;
            format.Trimming = StringTrimming.EllipsisCharacter;
            float top = h / 2f - 54;
            g.DrawString("Netping Pro", title, titleBrush, new RectangleF(left + offset, top, w - left - 20, 50), format);
            g.DrawString("Real-time network monitoring for Windows", tagline, taglineBrush,
                new RectangleF(left + offset, top + 50, w - left - 20, 24), format);

            float pills = Smooth((t - .28f) / .5f);
            float pillX = left + (1 - pills) * 8;
            float pillY = top + 84;
            DrawPill(g, pillX, pillY, $"Version {UpdateChecker.CurrentVersionText}", pills, strong: true);

            using var edge = new Pen(Color.FromArgb(40, 255, 255, 255));
            g.DrawLine(edge, 0, h - .5f, w, h - .5f);
        }

        private static float DrawPill(Graphics g, float x, float y, string text, float alpha, bool strong)
        {
            using var font = Pixel("Segoe UI Variable Text", 8.5f, FontStyle.Bold);
            SizeF size = g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic);
            var rect = new RectangleF(x, y, size.Width + 22, 24);
            using var path = DrawingTools.Rounded(rect, 12);
            using var fill = new SolidBrush(Alpha(Color.White, (strong ? .2f : .1f) * alpha));
            g.FillPath(fill, path);
            using var border = new Pen(Alpha(Color.White, .28f * alpha));
            g.DrawPath(border, path);
            using var brush = new SolidBrush(Alpha(Color.White, alpha));
            g.DrawString(text, font, brush, rect.X + 11, rect.Y + (rect.Height - size.Height) / 2f, StringFormat.GenericTypographic);
            return rect.Right;
        }

        // Router nodes on the right of the banner, as offsets from the right edge, linked to their neighbours.
        private static readonly PointF[] Nodes =
        [
            new(42, 38), new(112, 66), new(68, 122), new(162, 142), new(30, 186), new(122, 198),
            new(210, 98), new(244, 196), new(196, 30), new(268, 214), new(300, 34)
        ];
        private static readonly (int A, int B)[] Links = BuildLinks();

        private static (int, int)[] BuildLinks()
        {
            var links = new List<(int, int)>();
            for (int a = 0; a < Nodes.Length; a++)
                for (int b = a + 1; b < Nodes.Length; b++)
                {
                    float dx = Nodes[a].X - Nodes[b].X, dy = Nodes[a].Y - Nodes[b].Y;
                    if (dx * dx + dy * dy < 100 * 100) links.Add((a, b));
                }
            return links.ToArray();
        }

        // A quiet network map drifts slowly; one packet at a time travels a link.
        private static void DrawNetwork(Graphics g, float w, float h, float t)
        {
            float reveal = Smooth((t - .2f) / 1.2f);
            if (reveal <= 0) return;
            var points = new PointF[Nodes.Length];
            for (int i = 0; i < Nodes.Length; i++)
            {
                double period = 7 + i % 4 * 1.3;
                points[i] = new PointF(
                    w - Nodes[i].X + (float)Math.Sin(t * Math.PI * 2 / period + i) * 3,
                    Nodes[i].Y * h / 232f + (float)Math.Cos(t * Math.PI * 2 / (period + 2) + i * .7) * 3);
            }
            Color line = Color.FromArgb(170, 205, 255);
            foreach (var (a, b) in Links)
            {
                using var pen = new Pen(Alpha(line, .16f * reveal), 1f);
                g.DrawLine(pen, points[a], points[b]);
            }
            foreach (var point in points)
            {
                using var halo = new SolidBrush(Alpha(line, .1f * reveal));
                g.FillEllipse(halo, point.X - 5, point.Y - 5, 10, 10);
                using var node = new SolidBrush(Alpha(Color.White, .55f * reveal));
                g.FillEllipse(node, point.X - 2, point.Y - 2, 4, 4);
            }
            if (Links.Length == 0) return;
            const float hop = 2.6f;
            int index = (int)(t / hop) * 7 % Links.Length;
            float progress = Smooth(t % hop / hop * 1.25f);
            var (from, to) = Links[index];
            var packet = new PointF(points[from].X + (points[to].X - points[from].X) * progress,
                points[from].Y + (points[to].Y - points[from].Y) * progress);
            float glowAlpha = (float)Math.Sin(Math.Min(1f, progress) * Math.PI) * reveal;
            using (var glow = new SolidBrush(Alpha(Color.FromArgb(150, 220, 255), .28f * glowAlpha)))
                g.FillEllipse(glow, packet.X - 7, packet.Y - 7, 14, 14);
            using var core = new SolidBrush(Alpha(Color.White, .9f * glowAlpha));
            g.FillEllipse(core, packet.X - 2.5f, packet.Y - 2.5f, 5, 5);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) _logo?.Dispose();
            base.Dispose(disposing);
        }
    }

    // ------------------------------------------------------------------ feature tiles

    private sealed class FeatureTile : Control
    {
        private readonly AppTheme _theme;
        private readonly string _glyph;
        private readonly string _title;
        private readonly string _body;
        private readonly float _delay;
        private readonly bool _highlight;
        private float _reveal;
        private float _hover;
        private bool _hovered;

        public FeatureTile(AppTheme theme, string glyph, string title, string body, float delay, bool highlight = false)
        {
            _theme = theme;
            _glyph = glyph;
            _title = title;
            _body = body;
            _delay = delay;
            _highlight = highlight;
            AccessibleRole = AccessibleRole.StaticText;
            AccessibleName = title;
            AccessibleDescription = body;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = theme.Background;
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; base.OnMouseLeave(e); }

        // Returns true while the tile still needs repainting.
        public bool Advance(float time)
        {
            float reveal = Smooth((time - .25f - _delay) / .5f);
            float hover = _hover + ((_hovered ? 1f : 0f) - _hover) * .2f;
            if (Math.Abs(hover - (_hovered ? 1f : 0f)) < .01f) hover = _hovered ? 1f : 0f;
            bool changed = Math.Abs(reveal - _reveal) > .001f || Math.Abs(hover - _hover) > .001f;
            _reveal = reveal;
            _hover = hover;
            return changed;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            float scale = DeviceDpi / 96f;
            float w = Width / scale, h = Height / scale;
            if (w < 40 || h < 40) { e.Graphics.Clear(BackColor); return; }
            g.Clear(BackColor);
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            float r = _reveal;
            if (r <= 0) return;
            float lift = (1 - r) * 8 - _hover * 1.5f;
            Color Fade(Color color) => DrawingTools.Mix(_theme.Background, color, r);

            var rect = new RectangleF(.5f, 2f + lift, w - 1, h - 4);
            Color card = _highlight ? DrawingTools.Mix(_theme.Card, _theme.Online, .07f) : _theme.Card;
            using (var path = DrawingTools.Rounded(rect, 10))
            {
                using var fill = new SolidBrush(Fade(DrawingTools.Mix(card, _theme.Accent, _hover * .05f)));
                g.FillPath(fill, path);
                Color edge = _highlight ? DrawingTools.Mix(_theme.Border, _theme.Online, .35f) : _theme.Border;
                using var border = new Pen(Fade(DrawingTools.Mix(edge, _theme.Accent, _hover * .6f)));
                g.DrawPath(border, path);
            }

            Color tone = _highlight ? _theme.Online : _theme.Accent;
            var icon = new RectangleF(rect.X + 12, rect.Y + 11, 28, 28);
            using (var iconPath = DrawingTools.Rounded(icon, 8))
            using (var iconFill = new SolidBrush(Fade(DrawingTools.Mix(card, tone, .13f + _hover * .07f))))
                g.FillPath(iconFill, iconPath);
            if (CardActionButton.IconFontFamily is string family)
            {
                using var glyphFont = Pixel(family, 10.5f);
                using var glyphBrush = new SolidBrush(Fade(tone));
                using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(_glyph, glyphFont, glyphBrush, new RectangleF(icon.X, icon.Y + .5f, icon.Width, icon.Height), center);
            }

            // Compact tile: icon and title on one line, description underneath.
            float textLeft = icon.Right + 10;
            float textWidth = Math.Max(10, rect.Right - textLeft - 10);
            using var titleFont = Pixel("Segoe UI Variable Text", 10f, FontStyle.Bold);
            using var bodyFont = Pixel("Segoe UI Variable Text", 8.5f);
            using var titleBrush = new SolidBrush(Fade(_theme.Foreground));
            using var bodyBrush = new SolidBrush(Fade(_theme.Muted));
            using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.Trimming = StringTrimming.EllipsisWord;
            g.DrawString(_title, titleFont, titleBrush, new RectangleF(textLeft, icon.Y + 6, textWidth, 20), format);
            g.DrawString(_body, bodyFont, bodyBrush,
                new RectangleF(rect.X + 13, icon.Bottom + 7, rect.Width - 24, rect.Bottom - icon.Bottom - 8), format);
        }
    }

    // ------------------------------------------------------------------ security

    private sealed class SecurityCard : Control
    {
        private readonly AppTheme _theme;
        private readonly string _detail;
        private static readonly string[] Promises = ["Only hosts you add", "No network scanning", "No telemetry or tracking"];
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public float Time { get; set; }

        public SecurityCard(AppTheme theme)
        {
            _theme = theme;
            _detail = DistributionChannel.AllowsGitHubUpdates
                ? "Update checks ask GitHub for the latest version only. Your hosts and ping history never leave this PC."
                : "Updates come only from Microsoft Store. Your hosts and ping history never leave this PC.";
            AccessibleRole = AccessibleRole.StaticText;
            AccessibleName = "Private and secure by design";
            AccessibleDescription = string.Join(". ", Promises) + ". " + _detail;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = theme.Background;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            float scale = DeviceDpi / 96f;
            float w = Width / scale, h = Height / scale;
            if (w < 40 || h < 40) { e.Graphics.Clear(BackColor); return; }
            g.Clear(BackColor);
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            float r = Smooth((Time - .5f) / .5f);
            if (r <= 0) return;
            Color Fade(Color color) => DrawingTools.Mix(_theme.Background, color, r);
            Color safe = _theme.Online;

            var rect = new RectangleF(.5f, .5f + (1 - r) * 6, w - 1, h - 1);
            using (var path = DrawingTools.Rounded(rect, 12))
            {
                using var fill = new LinearGradientBrush(rect,
                    Fade(DrawingTools.Mix(_theme.Card, safe, .13f)), Fade(_theme.Card), 0f);
                g.FillPath(fill, path);
                using var border = new Pen(Fade(DrawingTools.Mix(_theme.Border, safe, .5f)));
                g.DrawPath(border, path);
            }

            // Shield badge: a solid green disc with a white shield, ringed by a soft halo.
            var badge = new RectangleF(rect.X + 20, rect.Y + (rect.Height - 58) / 2, 58, 58);
            using (var halo = new SolidBrush(Fade(DrawingTools.Mix(_theme.Card, safe, .16f))))
                g.FillEllipse(halo, RectangleF.Inflate(badge, 6, 6));
            using (var disc = new LinearGradientBrush(badge, Fade(DrawingTools.Mix(safe, Color.White, .12f)),
                Fade(DrawingTools.Mix(safe, Color.Black, .18f)), 60f))
                g.FillEllipse(disc, badge);
            if (CardActionButton.IconFontFamily is string family)
            {
                using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var shield = Pixel(family, 19f);
                using var white = new SolidBrush(Fade(Color.White));
                g.DrawString("\uEA18", shield, white, new RectangleF(badge.X, badge.Y + 1, badge.Width, badge.Height), center);
            }

            float left = badge.Right + 22;
            float width = Math.Max(10, rect.Right - left - 18);
            using var titleFont = Pixel("Segoe UI Variable Text", 11f, FontStyle.Bold);
            using var detailFont = Pixel("Segoe UI Variable Text", 8.8f);
            using var title = new SolidBrush(Fade(_theme.Foreground));
            using var muted = new SolidBrush(Fade(_theme.Muted));
            using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.Trimming = StringTrimming.EllipsisWord;
            g.DrawString("Private and secure by design", titleFont, title, new RectangleF(left, rect.Y + 15, width, 20), format);
            g.DrawString(_detail, detailFont, muted, new RectangleF(left, rect.Y + 38, width, 18), format);

            // Three promises as check-marked chips.
            using var chipFont = Pixel("Segoe UI Variable Text", 8.5f, FontStyle.Bold);
            using var checkFont = CardActionButton.IconFontFamily is string checkFamily ? Pixel(checkFamily, 7.5f) : null;
            float x = left;
            float y = rect.Y + rect.Height - 38;
            foreach (string promise in Promises)
            {
                SizeF text = g.MeasureString(promise, chipFont, PointF.Empty, StringFormat.GenericTypographic);
                var chip = new RectangleF(x, y, text.Width + 40, 24);
                if (chip.Right > rect.Right - 14) break;
                using (var chipPath = DrawingTools.Rounded(chip, 12))
                {
                    using var chipFill = new SolidBrush(Fade(DrawingTools.Mix(_theme.Card, safe, .14f)));
                    g.FillPath(chipFill, chipPath);
                }
                using var tone = new SolidBrush(Fade(safe));
                if (checkFont is not null)
                    g.DrawString("\uE73E", checkFont, tone, chip.X + 10, chip.Y + 6.5f, StringFormat.GenericTypographic);
                using var chipText = new SolidBrush(Fade(DrawingTools.Mix(_theme.Foreground, safe, .25f)));
                g.DrawString(promise, chipFont, chipText, chip.X + 28, chip.Y + (chip.Height - text.Height) / 2f, StringFormat.GenericTypographic);
                x = chip.Right + 8;
            }
        }
    }

    // ------------------------------------------------------------------ credits

    private sealed class CreditsCard : Control
    {
        private const float TopBand = 74;
        private readonly AppTheme _theme;
        private readonly Control _action;
        private bool _hovered;
        private float _turn;
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public float Time { get; set; }

        public CreditsCard(AppTheme theme, Control action)
        {
            _theme = theme;
            _action = action;
            AccessibleRole = AccessibleRole.Grouping;
            AccessibleName = "Created by KasarX. Publisher: Shubham Kasar. © 2026 Shubham Kasar. All rights reserved.";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = theme.Background;
            Controls.Add(action);
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true; base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e)
        {
            // Stay "hovered" while the pointer is over the website button inside the card.
            _hovered = ClientRectangle.Contains(PointToClient(Cursor.Position));
            base.OnMouseLeave(e);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            float scale = DeviceDpi / 96f;
            _action.Location = new Point(
                Width - _action.Width - (int)Math.Round(24 * scale),
                (int)Math.Round((TopBand * scale - _action.Height) / 2f + 6 * scale));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            float scale = DeviceDpi / 96f;
            float w = Width / scale, h = Height / scale;
            if (w < 40 || h < 40) { e.Graphics.Clear(BackColor); return; }
            g.Clear(BackColor);
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            float r = Smooth((Time - .6f) / .5f);
            if (_action.Visible != r > .5f) _action.Visible = r > .5f;
            if (r <= 0) return;
            Color Fade(Color color) => DrawingTools.Mix(_theme.Background, color, r);

            var rect = new RectangleF(.5f, .5f, w - 1, h - 1);
            Color card = DrawingTools.Mix(_theme.Card, _theme.Accent, .035f);
            if (rect.Height < TopBand + 30) return;
            using (var path = DrawingTools.Rounded(rect, 12))
            {
                using var fill = new SolidBrush(Fade(card));
                g.FillPath(fill, path);
                using var border = new Pen(Fade(_theme.Border));
                g.DrawPath(border, path);
            }

            using var caption = Pixel("Segoe UI Variable Text", 8.5f, FontStyle.Bold);
            using var small = Pixel("Segoe UI Variable Text", 9f);
            using var muted = new SolidBrush(Fade(_theme.Muted));
            var format = StringFormat.GenericTypographic;
            g.DrawString("CREATED BY", caption, muted, rect.X + 24, rect.Y + 14, format);
            DrawWordmark(g, new PointF(rect.X + 22, rect.Y + 30), r);

            using (var divider = new Pen(Fade(_theme.Border)))
                g.DrawLine(divider, rect.X + 24, rect.Y + TopBand + 8, rect.Right - 24, rect.Y + TopBand + 8);
            using var rights = (StringFormat)StringFormat.GenericTypographic.Clone();
            rights.Trimming = StringTrimming.EllipsisCharacter;
            rights.FormatFlags |= StringFormatFlags.NoWrap;
            g.DrawString("Publisher: Shubham Kasar   ·   © 2026 Shubham Kasar. All rights reserved.", small, muted,
                new RectangleF(rect.X + 24, rect.Y + TopBand + 19, rect.Width - 48, 20), rights);
        }

        // "Kasar" in the text colour with an aurora-gradient X, matching the KasarX website wordmark.
        // The X makes a quarter turn while the card is hovered, as it does on the site.
        private void DrawWordmark(Graphics g, PointF origin, float reveal)
        {
            _turn += ((_hovered ? 1f : 0f) - _turn) * .18f;
            using var family = new FontFamily("Segoe UI Variable Display");
            const float size = 32f;
            var format = StringFormat.GenericTypographic;
            using var kasar = new GraphicsPath();
            kasar.AddString("Kasar", family, (int)FontStyle.Bold, size, origin, format);
            RectangleF kasarBounds = kasar.GetBounds();
            using (var brush = new SolidBrush(DrawingTools.Mix(_theme.Background, _theme.Foreground, reveal)))
                g.FillPath(brush, kasar);

            using var x = new GraphicsPath();
            x.AddString("X", family, (int)FontStyle.Bold, size, new PointF(kasarBounds.Right + size * .01f, origin.Y), format);
            RectangleF xBounds = x.GetBounds();
            var center = new PointF(xBounds.X + xBounds.Width / 2, xBounds.Y + xBounds.Height / 2);
            // Overshoot easing, like the site's cubic-bezier(.3, 1.6, .5, 1).
            float e = _turn;
            float angle = 90f * (e + (float)Math.Sin(e * Math.PI) * .18f);
            const float grow = 1f;
            using (var transform = new Matrix())
            {
                transform.Translate(-center.X, -center.Y, MatrixOrder.Append);
                transform.Scale(grow, grow, MatrixOrder.Append);
                transform.Rotate(angle, MatrixOrder.Append);
                transform.Translate(center.X, center.Y, MatrixOrder.Append);
                x.Transform(transform);
            }
            RectangleF area = x.GetBounds();
            area.Inflate(2, 2);
            // The gradient drifts slowly back and forth, like the site's animated brand gradient.
            float shift = (float)(Math.Sin(Time * .8) * .5 + .5) * area.Width * .6f;
            var span = new RectangleF(area.X - area.Width * .6f + shift, area.Y, area.Width * 1.6f, Math.Max(1, area.Height));
            using var aurora = new LinearGradientBrush(span, Color.Black, Color.Black, 10f)
            {
                InterpolationColors = new ColorBlend
                {
                    Colors =
                    [
                        DrawingTools.Mix(_theme.Background, Color.FromArgb(0x9B, 0x7B, 0xFF), reveal),
                        DrawingTools.Mix(_theme.Background, Color.FromArgb(0x5F, 0xB4, 0xFF), reveal),
                        DrawingTools.Mix(_theme.Background, Color.FromArgb(0xFF, 0x7A, 0xC0), reveal)
                    ],
                    Positions = [0f, .45f, 1f]
                },
                WrapMode = WrapMode.TileFlipX
            };
            if (e > .02f)
                using (var glow = new Pen(Color.FromArgb((int)(34 * e * reveal), 0x9B, 0x7B, 0xFF), 4f) { LineJoin = LineJoin.Round })
                    g.DrawPath(glow, x);
            g.FillPath(aurora, x);
        }
    }
}
