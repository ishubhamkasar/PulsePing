using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace PulsePingNative;

internal sealed class AboutDialog : Form
{
    internal const string WebsiteUrl = "https://kasarx.i-shubhamkasar.workers.dev/software/netping-pro";

    private readonly AppTheme _theme;
    private readonly AboutHero _hero;
    private readonly CreditsCard _credits;
    private readonly List<FeatureTile> _tiles = [];
    private readonly System.Windows.Forms.Timer _animationTimer = new() { Interval = 16 };
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly TableLayoutPanel _content;
    private readonly Panel _viewport;

    public AboutDialog(AppTheme theme, Icon? appIcon)
    {
        _theme = theme;
        SuspendLayout();
        Text = "About Netping Pro";
        StartPosition = FormStartPosition.CenterParent;
        Font = Typography.Interface(10f);
        BackColor = theme.Background;
        ForeColor = theme.Foreground;
        ClientSize = new Size(720, 860);
        MinimumSize = new Size(620, 520);
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        if (appIcon is not null) Icon = appIcon;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            BackColor = theme.Background, Margin = Padding.Empty
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 232));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        _hero = new AboutHero(theme) { Dock = DockStyle.Fill, Margin = Padding.Empty };
        root.Controls.Add(_hero, 0, 0);

        _viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Margin = Padding.Empty, BackColor = theme.Background };
        root.Controls.Add(_viewport, 0, 1);
        _content = new TableLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, RowCount = 0, Padding = new Padding(26, 22, 26, 14),
            Margin = Padding.Empty, BackColor = theme.Background
        };
        _content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _viewport.Controls.Add(_content);

        AddRow(Caption("WHAT NETPING PRO DOES"));
        var grid = new TableLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top,
            ColumnCount = 2, RowCount = 0, Margin = new Padding(0, 0, 0, 18), BackColor = theme.Background,
            GrowStyle = TableLayoutPanelGrowStyle.AddRows
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        (string Glyph, string Title, string Body)[] features =
        [
            ("\uE9D9", "Live monitoring", "Watch up to six hosts side by side, probed every second by default."),
            ("\uE9D2", "Latency history", "Smooth live charts, response logs, averages and packet loss per host."),
            ("\uE774", "Visual traceroute", "See every router on the path, with names, network types and added delay."),
            ("\uEA8F", "Outage alerts", "Desktop and email alerts when a host goes down or comes back."),
            ("\uE718", "Pin and pop out", "Float any monitor in its own window, pinned above everything else."),
            (DistributionChannel.AllowsGitHubUpdates ? "\uE895" : "\uE719",
                DistributionChannel.AllowsGitHubUpdates ? "Stays up to date" : "Updates from the Store",
                DistributionChannel.AllowsGitHubUpdates
                    ? "Checks for new releases on launch, plus host import and export."
                    : "Microsoft Store keeps it current. Import and export host lists anytime.")
        ];
        for (int i = 0; i < features.Length; i++)
        {
            var tile = new FeatureTile(theme, features[i].Glyph, features[i].Title, features[i].Body, i * .07f)
            {
                Dock = DockStyle.Fill, Height = 88,
                Margin = new Padding(i % 2 == 0 ? 0 : 6, 0, i % 2 == 0 ? 6 : 0, 12)
            };
            _tiles.Add(tile);
            grid.Controls.Add(tile, i % 2, i / 2);
        }
        AddRow(grid);

        AddRow(Caption("PRIVACY BY DESIGN"));
        var privacy = new FeatureTile(theme, "\uE72E", "Your network stays yours",
            "Netping Pro pings only the addresses you enter. It never scans ranges, discovers devices or sends telemetry. " +
            (DistributionChannel.AllowsGitHubUpdates
                ? "Startup update checks contact GitHub without sending monitored addresses or ping history."
                : "Microsoft Store manages updates, so this edition never contacts GitHub."),
            .45f, highlight: true)
        { Dock = DockStyle.Top, Height = 98, Margin = new Padding(0, 0, 0, 18) };
        _tiles.Add(privacy);
        AddRow(privacy);

        _credits = new CreditsCard(theme) { Dock = DockStyle.Top, Height = 118, Margin = new Padding(0, 0, 0, 4) };
        AddRow(_credits);

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1,
            Padding = new Padding(24, 12, 24, 16), Margin = Padding.Empty, BackColor = theme.Background
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var hint = new Label
        {
            Text = "Product page, screenshots and support on the KasarX website.",
            Font = Typography.Interface(9f), ForeColor = theme.Muted, AutoSize = true,
            Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 12, 0), UseMnemonic = false
        };
        var website = new PillButton
        {
            Text = "Visit website", Glyph = "\uE774", Size = new Size(170, 40), Margin = new Padding(0, 0, 10, 0),
            Font = Typography.Interface(10f, FontStyle.Bold), FillColor = theme.Accent,
            HoverColor = theme.AccentHover, TextColor = Color.White, BackColor = theme.Background,
            AccessibleName = "Visit the Netping Pro website", AccessibleDescription = WebsiteUrl
        };
        website.Click += (_, _) => OpenWebsite();
        var close = new PillButton
        {
            Text = "Close", Size = new Size(112, 40), Margin = Padding.Empty,
            Font = Typography.Interface(10f, FontStyle.Bold), FillColor = theme.Card,
            HoverColor = DrawingTools.Mix(theme.Card, theme.Accent, .1f), TextColor = theme.Foreground,
            BackColor = theme.Background, DialogResult = DialogResult.OK
        };
        new ToolTip().SetToolTip(website, WebsiteUrl);
        footer.Controls.Add(hint, 0, 0);
        footer.Controls.Add(website, 1, 0);
        footer.Controls.Add(close, 2, 0);
        root.Controls.Add(footer, 0, 2);
        AcceptButton = close;
        CancelButton = close;

        _viewport.ClientSizeChanged += (_, _) => FitContent();
        Shown += (_, _) =>
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            Size = new Size(Math.Min(Width, area.Width - 24), Math.Min(Height, area.Height - 24));
            FitContent();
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

    private void FitContent()
    {
        // Reserve the scrollbar gutter even before it appears, avoiding reflow loops.
        int width = Math.Max(1, _viewport.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
        if (_content.Width != width || _content.MaximumSize.Width != width)
        {
            _content.MaximumSize = new Size(width, 0);
            _content.MinimumSize = new Size(width, 0);
            _content.Width = width;
        }
    }

    private void AddRow(Control control)
    {
        int row = _content.RowCount++;
        _content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _content.Controls.Add(control, 0, row);
    }

    private Label Caption(string text) => new()
    {
        Text = text, Font = Typography.Interface(8.5f, FontStyle.Bold), ForeColor = _theme.Muted,
        AutoSize = true, Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, 10), UseMnemonic = false
    };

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
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            Color deep = Color.FromArgb(7, 14, 31);
            using (var back = new LinearGradientBrush(new RectangleF(0, 0, w, h),
                DrawingTools.Mix(deep, _theme.Accent, .16f), DrawingTools.Mix(deep, _theme.Accent, .58f), 18f))
                g.FillRectangle(back, 0, 0, w, h);

            // Faint dot grid gives the banner depth without competing with the text.
            using (var dot = new SolidBrush(Color.FromArgb(16, 255, 255, 255)))
                for (float y = 12; y < h; y += 22)
                    for (float x = 12; x < w; x += 22)
                        g.FillEllipse(dot, x - 1, y - 1, 2, 2);

            float t = Time;
            var logoCenter = new PointF(92, h / 2f - 12);

            // Glow behind the logo.
            using (var glowPath = new GraphicsPath())
            {
                glowPath.AddEllipse(logoCenter.X - 130, logoCenter.Y - 130, 260, 260);
                using var glow = new PathGradientBrush(glowPath)
                {
                    CenterColor = Alpha(DrawingTools.Mix(_theme.Accent, Color.White, .25f), .45f),
                    SurroundColors = [Color.FromArgb(0, _theme.Accent)]
                };
                g.FillPath(glow, glowPath);
            }

            // Ping rings ripple out from the logo, like echoes on a sonar.
            for (int i = 0; i < 3; i++)
            {
                float p = (t / 2.7f + i / 3f) % 1f;
                float radius = 50 + p * 170;
                float alpha = (1 - p) * (1 - p) * .55f * Smooth(t / .8f);
                using var ring = new Pen(Alpha(Color.FromArgb(190, 225, 255), alpha), 1.4f);
                g.DrawEllipse(ring, logoCenter.X - radius, logoCenter.Y - radius, radius * 2, radius * 2);
            }

            DrawWave(g, w, h, t);

            // Logo pops in, then breathes gently.
            float enter = Smooth(t / .55f);
            float breathe = 1 + (float)Math.Sin(t * 2.2) * .015f;
            float size = 92 * (.82f + .18f * enter) * breathe;
            if (_logo is not null)
            {
                using var attributes = new System.Drawing.Imaging.ImageAttributes();
                var matrix = new System.Drawing.Imaging.ColorMatrix { Matrix33 = enter };
                attributes.SetColorMatrix(matrix);
                var dest = Rectangle.Round(new RectangleF(logoCenter.X - size / 2, logoCenter.Y - size / 2, size, size));
                g.DrawImage(_logo, dest, 0, 0, _logo.Width, _logo.Height, GraphicsUnit.Pixel, attributes);
            }

            // Title block slides in after the logo.
            float text = Smooth((t - .15f) / .6f);
            float offset = (1 - text) * 14;
            float left = 172;
            using var title = Pixel("Segoe UI Variable Display", 28f, FontStyle.Bold);
            using var tagline = Pixel("Segoe UI Variable Text", 11.5f);
            using var titleBrush = new SolidBrush(Alpha(Color.White, text));
            using var taglineBrush = new SolidBrush(Alpha(Color.FromArgb(214, 228, 250), text * .92f));
            using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.FormatFlags |= StringFormatFlags.NoWrap;
            format.Trimming = StringTrimming.EllipsisCharacter;
            float top = h / 2f - 62;
            g.DrawString("Netping Pro", title, titleBrush, new RectangleF(left + offset, top, w - left - 20, 50), format);
            g.DrawString("Real-time network monitoring for Windows", tagline, taglineBrush,
                new RectangleF(left + offset, top + 50, w - left - 20, 24), format);

            float pills = Smooth((t - .35f) / .6f);
            float pillX = left + (1 - pills) * 14;
            float pillY = top + 84;
            pillX = DrawPill(g, pillX, pillY, $"Version {UpdateChecker.CurrentVersionText}", pills, strong: true);
            pillX = DrawPill(g, pillX + 8, pillY, DistributionChannel.AllowsGitHubUpdates ? "Direct download" : "Microsoft Store", pills, strong: false);
            DrawPill(g, pillX + 8, pillY, "Free", pills, strong: false);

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

        // A latency trace scrolls along the bottom of the banner, with a pulse every few hundred pixels.
        private static void DrawWave(Graphics g, float w, float h, float t)
        {
            float baseLine = h - 30;
            var points = new List<PointF>();
            for (float x = 0; x <= w + 4; x += 3)
            {
                float u = x + t * 70;
                float y = (float)(Math.Sin(u / 37f) * 2.2 + Math.Sin(u / 13f) * .9);
                float beat = u % 230 - 115;
                y -= 22f * (float)Math.Exp(-(beat * beat) / 34f);
                y += 9f * (float)Math.Exp(-((beat - 9) * (beat - 9)) / 22f);
                points.Add(new PointF(x, baseLine + y));
            }
            var span = new RectangleF(0, 0, Math.Max(1, w), 1);
            float reveal = Smooth(t / 1.1f);
            using var fade = new LinearGradientBrush(span, Color.Transparent, Color.Transparent, 0f)
            {
                InterpolationColors = new ColorBlend
                {
                    Colors =
                    [
                        Color.FromArgb(0, 120, 220, 255),
                        Alpha(Color.FromArgb(120, 220, 255), .75f * reveal),
                        Alpha(Color.FromArgb(160, 235, 255), .9f * reveal),
                        Color.FromArgb(0, 120, 220, 255)
                    ],
                    Positions = [0f, .35f, .8f, 1f]
                }
            };
            var trace = points.ToArray();
            using (var glow = new Pen(Color.FromArgb((int)(22 * reveal), 120, 220, 255), 7f) { LineJoin = LineJoin.Round })
                g.DrawLines(glow, trace);
            using var line = new Pen(fade, 1.6f) { LineJoin = LineJoin.Round };
            g.DrawLines(line, trace);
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
            g.Clear(BackColor);
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            float r = _reveal;
            if (r <= 0) return;
            float lift = (1 - r) * 10 - _hover * 2;
            Color Fade(Color color) => DrawingTools.Mix(_theme.Background, color, r);

            var rect = new RectangleF(.5f, 2.5f + lift, w - 1, h - 5);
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
            var icon = new RectangleF(rect.X + 14, rect.Y + 14, 38, 38);
            using (var iconPath = DrawingTools.Rounded(icon, 10))
            using (var iconFill = new SolidBrush(Fade(DrawingTools.Mix(card, tone, .13f + _hover * .07f))))
                g.FillPath(iconFill, iconPath);
            if (CardActionButton.IconFontFamily is string family)
            {
                using var glyphFont = Pixel(family, 12.5f);
                using var glyphBrush = new SolidBrush(Fade(tone));
                using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(_glyph, glyphFont, glyphBrush, new RectangleF(icon.X, icon.Y + .5f, icon.Width, icon.Height), center);
            }

            float textLeft = icon.Right + 14;
            float textWidth = Math.Max(10, rect.Right - textLeft - 14);
            using var titleFont = Pixel("Segoe UI Variable Text", 10.5f, FontStyle.Bold);
            using var bodyFont = Pixel("Segoe UI Variable Text", 9f);
            using var titleBrush = new SolidBrush(Fade(_theme.Foreground));
            using var bodyBrush = new SolidBrush(Fade(_theme.Muted));
            using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.Trimming = StringTrimming.EllipsisWord;
            g.DrawString(_title, titleFont, titleBrush, new RectangleF(textLeft, rect.Y + 15, textWidth, 20), format);
            g.DrawString(_body, bodyFont, bodyBrush, new RectangleF(textLeft, rect.Y + 39, textWidth, rect.Bottom - rect.Y - 47), format);
        }
    }

    // ------------------------------------------------------------------ credits

    private sealed class CreditsCard : Control
    {
        private readonly AppTheme _theme;
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public float Time { get; set; }

        public CreditsCard(AppTheme theme)
        {
            _theme = theme;
            AccessibleRole = AccessibleRole.StaticText;
            AccessibleName = "Created and developed by Shubham Kasar. Publisher: Shubham Kasar. © 2026 Shubham Kasar. All rights reserved.";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = theme.Background;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            float scale = DeviceDpi / 96f;
            float w = Width / scale, h = Height / scale;
            g.Clear(BackColor);
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            float r = Smooth((Time - .75f) / .6f);
            if (r <= 0) return;
            Color Fade(Color color) => DrawingTools.Mix(_theme.Background, color, r);

            var rect = new RectangleF(.5f, .5f + (1 - r) * 10, w - 1, h - 1);
            using (var path = DrawingTools.Rounded(rect, 12))
            {
                using var fill = new LinearGradientBrush(rect,
                    Fade(DrawingTools.Mix(_theme.Card, _theme.Accent, .1f)), Fade(_theme.Card), 0f);
                g.FillPath(fill, path);
                using var border = new Pen(Fade(DrawingTools.Mix(_theme.Border, _theme.Accent, .25f)));
                g.DrawPath(border, path);
            }

            using var caption = Pixel("Segoe UI Variable Text", 8.5f, FontStyle.Bold);
            using var small = Pixel("Segoe UI Variable Text", 9f);
            using var muted = new SolidBrush(Fade(_theme.Muted));
            var format = StringFormat.GenericTypographic;
            g.DrawString("CREATED AND DEVELOPED BY", caption, muted, rect.X + 22, rect.Y + 18, format);

            // The name carries a slow light sweep, a signature touch kept from the original About window.
            using var nameFamily = new FontFamily("Segoe UI Variable Display");
            using var letters = new GraphicsPath();
            letters.AddString("Shubham Kasar", nameFamily, (int)FontStyle.Bold, 30f, new PointF(rect.X + 20, rect.Y + 36), format);
            using (var nameBrush = new SolidBrush(Fade(_theme.Foreground))) g.FillPath(nameBrush, letters);
            RectangleF bounds = letters.GetBounds();
            var state = g.Save();
            g.SetClip(letters, CombineMode.Intersect);
            float phase = (Time * .22f) % 1f;
            float x = bounds.Left - 50 + (bounds.Width + 100) * phase;
            using (var sweep = new LinearGradientBrush(new RectangleF(x - 26, 0, 52, 1), Color.Transparent, Color.Transparent, 0f)
            {
                InterpolationColors = new ColorBlend
                {
                    Colors = [Color.FromArgb(0, _theme.Accent), Alpha(_theme.Accent, .85f * r), Color.FromArgb(0, _theme.Accent)],
                    Positions = [0f, .5f, 1f]
                }
            })
                g.FillRectangle(sweep, x - 26, bounds.Top, 52, bounds.Height);
            g.Restore(state);

            g.DrawString("Publisher: Shubham Kasar  ·  © 2026 Shubham Kasar. All rights reserved.", small, muted,
                new RectangleF(rect.X + 22, rect.Y + 82, rect.Width - 40, 20), format);
        }
    }
}
