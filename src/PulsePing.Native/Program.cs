// Netping Pro - native Windows ICMP monitor
// Copyright (C) 2026 Shubham Kasar
// SPDX-License-Identifier: GPL-3.0-only

using System.Drawing.Drawing2D;
using System.ComponentModel;
using System.Text.Json;

namespace PulsePingNative;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Length == 1 && args[0] == "--apply-update")
        {
            if (DistributionChannel.AllowsGitHubUpdates) UpdateInstaller.Run();
            return;
        }
        using var form = new MainForm(AppSettings.Load(AppSettings.DefaultPath), AppSettings.DefaultPath);
        using var readiness = new System.Windows.Forms.Timer { Interval = 3000 };
        if (DistributionChannel.AllowsGitHubUpdates && args.Length == 3 && args[0] == "--update-ready")
        {
            // A UI-thread tick after Shown proves the message loop is responsive.
            form.Shown += (_, _) => readiness.Start();
            readiness.Tick += async (_, _) =>
            {
                readiness.Stop();
                await UpdateReadiness.SignalAsync(args[1], args[2]);
            };
        }
        Application.Run(form);
    }
}

internal enum VisualStyle { Modern, Classic, Native }

internal sealed record AppTheme(
    Color Background,
    Color Toolbar,
    Color Card,
    Color Input,
    Color Foreground,
    Color Muted,
    Color Border,
    Color Accent,
    Color AccentHover,
    Color Online,
    Color OnlineCard,
    Color Offline,
    Color OfflineCard,
    Color Separator)
{
    public bool IsDark => Background.GetBrightness() < .45f;
}

internal static class Themes
{
    public static readonly AppTheme Light = new(
        Color.FromArgb(240, 244, 250), Color.White,
        Color.FromArgb(251, 252, 255), Color.White,
        Color.FromArgb(12, 25, 43), Color.FromArgb(102, 117, 139),
        Color.FromArgb(203, 216, 235), Color.FromArgb(10, 132, 255),
        Color.FromArgb(0, 112, 224), Color.FromArgb(10, 135, 84),
        Color.FromArgb(211, 243, 227), Color.FromArgb(194, 52, 73),
        Color.FromArgb(250, 222, 228),
        Color.FromArgb(220, 230, 243));

    public static readonly AppTheme Dark = new(
        Color.FromArgb(10, 14, 22), Color.FromArgb(18, 24, 35),
        Color.FromArgb(22, 29, 42), Color.FromArgb(13, 20, 32),
        Color.FromArgb(247, 249, 253), Color.FromArgb(157, 170, 192),
        Color.FromArgb(46, 59, 80), Color.FromArgb(79, 140, 255),
        Color.FromArgb(112, 165, 255), Color.FromArgb(52, 227, 154),
        Color.FromArgb(11, 48, 37), Color.FromArgb(255, 98, 116),
        Color.FromArgb(58, 21, 29),
        Color.FromArgb(42, 55, 74));

    // Modern: the NetPing website look — lavender canvas, white rounded cards, violet accent.
    public static readonly AppTheme ModernLight = new(
        Color.FromArgb(244, 242, 251), Color.FromArgb(252, 251, 255),
        Color.White, Color.FromArgb(249, 248, 254),
        Color.FromArgb(22, 19, 47), Color.FromArgb(128, 125, 158),
        Color.FromArgb(229, 227, 240), Color.FromArgb(124, 92, 255),
        Color.FromArgb(104, 72, 238), Color.FromArgb(14, 164, 114),
        Color.FromArgb(230, 247, 240), Color.FromArgb(225, 29, 72),
        Color.FromArgb(255, 241, 243),
        Color.FromArgb(236, 234, 245));

    public static readonly AppTheme ModernDark = new(
        Color.FromArgb(13, 11, 26), Color.FromArgb(20, 18, 38),
        Color.FromArgb(27, 24, 48), Color.FromArgb(19, 17, 36),
        Color.FromArgb(240, 238, 252), Color.FromArgb(150, 146, 182),
        Color.FromArgb(50, 46, 82), Color.FromArgb(139, 112, 255),
        Color.FromArgb(160, 138, 255), Color.FromArgb(52, 211, 153),
        Color.FromArgb(17, 46, 40), Color.FromArgb(251, 113, 133),
        Color.FromArgb(54, 21, 34),
        Color.FromArgb(42, 38, 70));

    // Native: Windows system colours, so the app follows the user's own palette.
    public static AppTheme NativeLight => new(
        SystemColors.Control, SystemColors.Control,
        SystemColors.Window, SystemColors.Window,
        SystemColors.WindowText, SystemColors.GrayText,
        SystemColors.ControlDark, SystemColors.Highlight,
        DrawingTools.Mix(SystemColors.Highlight, Color.Black, .15f), Color.FromArgb(16, 124, 16),
        DrawingTools.Mix(SystemColors.Window, Color.FromArgb(16, 124, 16), .07f), Color.FromArgb(196, 43, 28),
        DrawingTools.Mix(SystemColors.Window, Color.FromArgb(196, 43, 28), .07f),
        SystemColors.ControlLight);

    public static readonly AppTheme NativeDark = new(
        Color.FromArgb(32, 32, 32), Color.FromArgb(32, 32, 32),
        Color.FromArgb(43, 43, 43), Color.FromArgb(45, 45, 45),
        Color.White, Color.FromArgb(170, 170, 170),
        Color.FromArgb(72, 72, 72), Color.FromArgb(0, 120, 212),
        Color.FromArgb(26, 140, 230), Color.FromArgb(108, 203, 95),
        Color.FromArgb(38, 54, 38), Color.FromArgb(255, 153, 164),
        Color.FromArgb(62, 36, 38),
        Color.FromArgb(60, 60, 60));

    private static AppTheme? _nativeLight;

    public static AppTheme For(VisualStyle style, bool dark) => style switch
    {
        VisualStyle.Modern => dark ? ModernDark : ModernLight,
        VisualStyle.Native => dark ? NativeDark : (_nativeLight ??= NativeLight),
        _ => dark ? Dark : Light
    };
}
internal static class Typography
{
    // Windows' variable UI family keeps every surface crisp at fractional DPI.
    public static Font Royal(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI Variable Display", size, style, GraphicsUnit.Point);

    // Monospace for addresses and timings in the Modern style; Cascadia ships with Windows 11.
    public static readonly string MonoFamily = PickMono();
    private static string PickMono()
    {
        try
        {
            using var installed = new System.Drawing.Text.InstalledFontCollection();
            var names = installed.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return names.Contains("Cascadia Mono") ? "Cascadia Mono" : names.Contains("Cascadia Code") ? "Cascadia Code" : "Consolas";
        }
        catch { return "Consolas"; }
    }

    public static Font Interface(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI Variable Text", size, style, GraphicsUnit.Point);
}

internal static class DrawingTools
{
    public static GraphicsPath Rounded(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float diameter = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
        // A control can be painted at zero size mid-layout; GDI+ rejects zero-sized arcs.
        if (rect.Width <= 0 || rect.Height <= 0) return path;
        if (diameter <= 0) { path.AddRectangle(rect); return path; }
        var arc = new RectangleF(rect.X, rect.Y, diameter, diameter);
        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Color Mix(Color a, Color b, float amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return Color.FromArgb(
            (int)(a.R + (b.R - a.R) * amount),
            (int)(a.G + (b.G - a.G) * amount),
            (int)(a.B + (b.B - a.B) * amount));
    }
}

internal sealed class PillButton : Button, HoverAnimator.IHoverAnimated
{
    private bool _hovered, _pressed;
    private float _hover, _press;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = Color.White;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color HoverColor { get; set; } = Color.Gainsboro;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color TextColor { get; set; } = Color.Black;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Glyph { get; set; } = "";
    // Null keeps the capsule shape; the Native style uses small Windows-like corners.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float? CornerRadius { get; set; }
    internal Color? TabTint;
    internal Action<Graphics>? Overlay;

    public PillButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
        TabStop = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
    }

    protected override void OnMouseEnter(EventArgs e) { _hovered = true; HoverAnimator.Start(this); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hovered = _pressed = false; HoverAnimator.Start(this); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { _pressed = true; HoverAnimator.Start(this); }
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        HoverAnimator.Start(this);
        base.OnMouseUp(e);
    }

    bool HoverAnimator.IHoverAnimated.Advance(double elapsed)
    {
        _hover = HoverAnimator.Toward(_hover, _hovered ? 1 : 0, elapsed, Motion.HoverSeconds);
        _press = HoverAnimator.Toward(_press, _pressed ? 1 : 0, elapsed, Motion.PressSeconds);
        Invalidate();
        return _hover != (_hovered ? 1 : 0) || _press != (_pressed ? 1 : 0);
    }

    // Hover eases in over ~120 ms; a press deepens the fill slightly so clicks feel physical.
    private Color CurrentFill
    {
        get
        {
            Color fill = DrawingTools.Mix(FillColor, HoverColor, Motion.SmoothStep(_hover));
            if (_press <= 0) return fill;
            bool lightText = TextColor.GetBrightness() > .6f;
            return DrawingTools.Mix(fill, lightText ? Color.Black : TextColor, (lightText ? .12f : .08f) * _press);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        var rect = new RectangleF(1, 1, Width - 2, Height - 2);
        if (TabTint is Color tint && Width > 4 && Height > 4)
        {
            DrawGlassTab(e.Graphics, tint);
        }
        else
        {
            using var path = DrawingTools.Rounded(rect, CornerRadius * DeviceDpi / 96f ?? Height / 2f);
            using var brush = new SolidBrush(CurrentFill);
            e.Graphics.FillPath(brush, path);
            using var border = new Pen(DrawingTools.Mix(FillColor, TextColor, .12f));
            e.Graphics.DrawPath(border, path);
        }

        string label = string.IsNullOrWhiteSpace(Glyph) ? Text : $"{Glyph}  {Text}".TrimEnd();
        Color textColor = TabTint.HasValue && SystemInformation.HighContrast ? SystemColors.ControlText : TextColor;
        bool moreMenu = string.IsNullOrEmpty(Glyph) && Text == "•••";
        string labelText = moreMenu ? "" : Text;
        string? iconGlyph = moreMenu ? "\uE712" : Glyph switch
        {
            "▶" => "\uE768",
            "Ⅱ" => "\uE769",
            "✓" => "\uE73E",
            "+" => "\uE710",
            { Length: 1 } g when g[0] >= '\uE000' && g[0] <= '\uF8FF' => g,
            _ => null
        };
        if (iconGlyph is not null && CardActionButton.IconFontFamily is string iconFamily)
        {
            // Draw the symbol from the Windows icon font, then the label beside it.
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
            using var iconFont = new Font(iconFamily, Font.SizeInPoints * .82f, FontStyle.Regular, GraphicsUnit.Point);
            Size iconSize = TextRenderer.MeasureText(e.Graphics, iconGlyph, iconFont, Size.Empty, flags);
            Size textSize = string.IsNullOrEmpty(labelText) ? Size.Empty
                : TextRenderer.MeasureText(e.Graphics, labelText, Font, Size.Empty, flags);
            int gap = string.IsNullOrEmpty(labelText) ? 0 : (int)Math.Round(7 * DeviceDpi / 96f);
            int total = iconSize.Width + gap + textSize.Width;
            int x = Math.Max(2, (Width - Padding.Right - total) / 2);
            TextRenderer.DrawText(e.Graphics, iconGlyph, iconFont,
                new Rectangle(x, 0, iconSize.Width, Height), textColor, flags);
            if (textSize.Width > 0)
                TextRenderer.DrawText(e.Graphics, labelText, Font,
                    new Rectangle(x + iconSize.Width + gap, 0, Math.Max(1, Width - x - iconSize.Width - gap - 2), Height),
                    textColor, flags | TextFormatFlags.EndEllipsis);
        }
        else
            TextRenderer.DrawText(e.Graphics, label, Font, ClientRectangle, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        if (TabTint.HasValue && Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4), textColor, BackColor);
        else if (!TabTint.HasValue && Focused && ShowFocusCues && Width > 6 && Height > 6)
        {
            // A rounded ring keeps keyboard focus visible without the dotted Win32 rectangle.
            using var ring = DrawingTools.Rounded(new RectangleF(1.5f, 1.5f, Width - 3, Height - 3), CornerRadius * DeviceDpi / 96f ?? (Height - 3) / 2f);
            using var pen = new Pen(SystemInformation.HighContrast ? SystemColors.Highlight
                : DrawingTools.Mix(FillColor, TextColor, .55f), Math.Max(1.5f, DeviceDpi / 64f));
            e.Graphics.DrawPath(pen, ring);
        }
        // Icon-only buttons draw their own picture on top (Columns layout, theme chevron).
        Overlay?.Invoke(e.Graphics);
    }

    private void DrawGlassTab(Graphics graphics, Color tint)
    {
        float right = Width - 1f;
        float bottom = Height - 1f;
        float corner = Math.Min(8f * DeviceDpi / 96f, Math.Min((right - 1) / 2f, bottom - 1));
        using var outline = new GraphicsPath();
        outline.AddLine(1, bottom, 1, 1 + corner);
        outline.AddArc(1, 1, 2 * corner, 2 * corner, 180, 90);
        outline.AddArc(right - 2 * corner, 1, 2 * corner, 2 * corner, 270, 90);
        outline.AddLine(right, 1 + corner, right, bottom);

        bool highContrast = SystemInformation.HighContrast;
        bool dark = BackColor.GetBrightness() < .45f;
        float hover = Motion.SmoothStep(_hover);
        Color baseTint = DrawingTools.Mix(BackColor, tint, .10f + .12f * hover);
        Color highlight = DrawingTools.Mix(baseTint, Color.White, dark ? .15f : .75f);
        using var glass = new LinearGradientBrush(ClientRectangle,
            highContrast ? SystemColors.ButtonFace : highlight,
            highContrast ? SystemColors.ButtonFace : baseTint, LinearGradientMode.Vertical);
        if (!highContrast)
        {
            glass.InterpolationColors = new ColorBlend
            {
                Positions = [0f, .28f, .68f, 1f],
                Colors = [highlight, baseTint, DrawingTools.Mix(baseTint, tint, .045f), BackColor]
            };
        }
        graphics.FillPath(glass, outline);
        using var rim = new Pen(highContrast ? SystemColors.ControlText : DrawingTools.Mix(baseTint, tint, .24f + .22f * hover));
        graphics.DrawPath(rim, outline);
    }
}

internal sealed class BrandMark : Control
{
    private readonly Image? _logo;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Accent { get; set; } = Color.DodgerBlue;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float AnimationPhase { get; set; }

    public BrandMark()
    {
        using var source = typeof(BrandMark).Assembly.GetManifestResourceStream("NetPing.AppLogo.png");
        if (source is not null) { using var image = Image.FromStream(source); _logo = new Bitmap(image); }
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_logo is null) return;
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        int size = Math.Min(Width, Height);
        e.Graphics.DrawImage(_logo, (Width - size) / 2, (Height - size) / 2, size, size);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _logo?.Dispose();
        base.Dispose(disposing);
    }
}

internal enum CardActionKind { Settings, PopOut, Pin, Close }

internal sealed class CardActionButton : Control, HoverAnimator.IHoverAnimated
{
    private bool _hovered;
    private float _hover;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CardActionKind Kind { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color IconColor { get; set; } = Color.SlateGray;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color HoverColor { get; set; } = Color.AliceBlue;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color ActiveColor { get; set; } = Color.DodgerBlue;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsActive { get; set; }

    public CardActionButton()
    {
        Cursor = Cursors.Hand;
        TabStop = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        AccessibleRole = AccessibleRole.PushButton;
    }

    internal static readonly string? IconFontFamily = FindIconFont();
    private static string? FindIconFont()
    {
        try
        {
            using var installed = new System.Drawing.Text.InstalledFontCollection();
            var names = installed.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return names.Contains("Segoe Fluent Icons") ? "Segoe Fluent Icons"
                : names.Contains("Segoe MDL2 Assets") ? "Segoe MDL2 Assets" : null;
        }
        catch { return null; }
    }

    protected override void OnMouseEnter(EventArgs e) { _hovered = true; HoverAnimator.Start(this); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hovered = false; HoverAnimator.Start(this); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // A focusable icon button must also work from the keyboard.
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            e.Handled = e.SuppressKeyPress = true;
            OnClick(EventArgs.Empty);
        }
        base.OnKeyDown(e);
    }

    bool HoverAnimator.IHoverAnimated.Advance(double elapsed)
    {
        _hover = HoverAnimator.Toward(_hover, _hovered ? 1 : 0, elapsed, Motion.HoverSeconds);
        Invalidate();
        return _hover != (_hovered ? 1 : 0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        e.Graphics.ScaleTransform(DeviceDpi / 96f, DeviceDpi / 96f);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float hover = Motion.SmoothStep(_hover);
        var plate = new RectangleF(1, 1, (Width * 96f / DeviceDpi) - 2, (Height * 96f / DeviceDpi) - 2);
        if (hover > 0 || IsActive)
        {
            using var hoverPath = DrawingTools.Rounded(plate, 6);
            Color target = IsActive
                ? DrawingTools.Mix(BackColor, ActiveColor, .14f)
                : Kind == CardActionKind.Close && IconFontFamily is not null
                    ? DrawingTools.Mix(BackColor, Color.FromArgb(0xD1, 0x34, 0x38), .14f)
                    : HoverColor;
            using var hoverBrush = new SolidBrush(IsActive ? target : DrawingTools.Mix(BackColor, target, hover));
            e.Graphics.FillPath(hoverBrush, hoverPath);
        }
        if (Focused && ShowFocusCues && plate.Width > 4 && plate.Height > 4)
        {
            // The same rounded focus ring language as the pill buttons, never the dotted Win32 box.
            using var ringPath = DrawingTools.Rounded(new RectangleF(plate.X + .5f, plate.Y + .5f, plate.Width - 1, plate.Height - 1), 6);
            using var ring = new Pen(SystemInformation.HighContrast ? SystemColors.Highlight : ActiveColor, 1.5f);
            e.Graphics.DrawPath(ring, ringPath);
        }

        // Prefer the Windows icon font so these match the rest of Windows 11.
        if (IconFontFamily is string family)
        {
            bool close = Kind == CardActionKind.Close;
            Color glyphColor = IsActive ? ActiveColor
                : close ? DrawingTools.Mix(IconColor, Color.FromArgb(0xD1, 0x34, 0x38), hover)
                : DrawingTools.Mix(IconColor, ActiveColor, .45f * hover);
            string glyph = Kind switch
            {
                CardActionKind.Close => "\uE8BB",
                CardActionKind.PopOut => "\uE8A7",
                CardActionKind.Pin => "\uE718",
                _ => "\uE713"
            };
            e.Graphics.ResetTransform();
            float size = (close ? 11f : 14f) * DeviceDpi / 96f;
            using var iconFont = new Font(family, size, GraphicsUnit.Pixel);
            TextRenderer.DrawText(e.Graphics, glyph, iconFont, ClientRectangle, glyphColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            return;
        }

        float cx = (Width * 96f / DeviceDpi) / 2f, cy = (Height * 96f / DeviceDpi) / 2f;
        e.Graphics.TranslateTransform(cx, cy);
        e.Graphics.ScaleTransform(.84f, .84f);
        e.Graphics.TranslateTransform(-cx, -cy);
        using var pen = new Pen(IsActive ? ActiveColor : IconColor, 1.65f)
        { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        if (Kind == CardActionKind.Close)
        {
            e.Graphics.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
            e.Graphics.DrawLine(pen, cx + 5, cy - 5, cx - 5, cy + 5);
        }
        else if (Kind == CardActionKind.PopOut)
        {
            e.Graphics.DrawRectangle(pen, cx - 7, cy - 3, 10, 10);
            e.Graphics.DrawLine(pen, cx - 1, cy + 1, cx + 7, cy - 7);
            e.Graphics.DrawLine(pen, cx + 2, cy - 7, cx + 7, cy - 7);
            e.Graphics.DrawLine(pen, cx + 7, cy - 7, cx + 7, cy - 2);
        }
        else if (Kind == CardActionKind.Pin)
        {
            using var cap = DrawingTools.Rounded(new RectangleF(cx - 6, cy - 8, 12, 7), 2.5f);
            e.Graphics.DrawPath(pen, cap);
            e.Graphics.DrawLine(pen, cx - 5, cy - 1, cx + 5, cy - 1);
            e.Graphics.DrawLine(pen, cx, cy - 1, cx, cy + 7);
            e.Graphics.DrawLine(pen, cx, cy + 7, cx - 2, cy + 4);
        }
        else
        {
            for (int i = -1; i <= 1; i++)
            {
                float y = cy + i * 6;
                float knob = i == -1 ? cx + 4 : i == 0 ? cx - 4 : cx + 2;
                e.Graphics.DrawLine(pen, cx - 8, y, cx + 8, y);
                using var fill = new SolidBrush(BackColor);
                e.Graphics.FillEllipse(fill, knob - 2, y - 2, 4, 4);
                e.Graphics.DrawEllipse(pen, knob - 2, y - 2, 4, 4);
            }
        }
    }
}

internal sealed class CanvasPanel : Panel
{
    public CanvasPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
    }
}

internal sealed partial class MainForm : Form
{
    internal const int StartupWidth = 760;
    // Two full Modern cards side by side and the ping log open with five lines, nothing cut off.
    internal const int StartupHeight = 520;
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute,
        ref int value, int valueSize);

    private readonly CanvasPanel _toolbar = new() { Dock = DockStyle.Top, Height = 42 };
    private readonly Panel _dashboardViewport = new() { Dock = DockStyle.Fill };
    private readonly CanvasPanel _board = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly DashboardScrollBar _darkScrollBar;
    private readonly HostStatusToast _statusToast = new();
    private bool _layingOutCards;
    private readonly HostRegistry _hosts = new();
    // Layout projection only; ownership never depends on docking.
    private List<MonitorCard> _cards => _hosts.All.Where(h => h.Window is null).Select(h => h.Card).ToList();
    private bool _hostsClosed;
    private readonly PillButton _addButton = new();
    private readonly PillButton _columnsButton = new();
    private readonly PillButton _bulkButton = new();
    private readonly PillButton _menuButton = new();
    private readonly PillButton _themeButton = new();
    private readonly ToolTip _toolbarTips = new();
    private ContextMenuStrip? _dashboardMenu;
    private ContextMenuStrip? _columnMenu;
    private readonly CancellationTokenSource _lifetimeCancellation = new();
    private AppTheme _theme = Themes.Light;
    private VisualStyle _style = VisualStyle.Classic;
    private readonly PingLogPanel _pingLog = new() { Dock = DockStyle.Bottom };
    private int _layoutColumns = 2;
    private bool _sideBySide;
    private bool _updateCheckRunning;
    private AppSettings _settings = AppSettings.Defaults;
    private string? _settingsPath;

    public MainForm() : this(AppSettings.Defaults, settingsPath: null) { }

    internal MainForm(AppSettings settings, string? settingsPath)
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Netping Pro";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(StartupWidth, StartupHeight);
        MinimumSize = new Size(420, 330);
        Font = Typography.Interface(9.5f);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        _darkScrollBar = new DashboardScrollBar(_board);
        _dashboardViewport.Controls.Add(_board);
        _dashboardViewport.Controls.Add(_darkScrollBar);
        _darkScrollBar.BringToFront();
        Controls.Add(_dashboardViewport);
        Controls.Add(_pingLog);
        Controls.Add(_toolbar);
        _toolbar.Paint += (_, e) =>
        {
            using var pen = new Pen(_theme.Border);
            e.Graphics.DrawLine(pen, 0, _toolbar.Height - 1, _toolbar.Width, _toolbar.Height - 1);
            DrawFleetSummary(e.Graphics);
        };

        _addButton.Click += (_, _) => AddCard(true);
        _toolbar.Controls.Add(_addButton);

        // Hovering the Columns icon shows the layouts at once; a click or the keyboard opens the same choices as a menu.
        _columnsButton.MouseEnter += (_, _) => ShowColumnFlyout();
        _columnsButton.Click += (sender, e) => { if (_columnFlyout is not { IsDisposed: false }) ShowColumnMenu(sender, e); };
        _columnsButton.Overlay = DrawColumnsIcon;
        _toolbar.Controls.Add(_columnsButton);
        _bulkButton.AccessibleDescription = "Starts configured hosts or pauses active monitors. Shortcut F5.";
        _bulkButton.Click += (_, _) => ToggleAllMonitors();
        _toolbar.Controls.Add(_bulkButton);
        // One click flips light and dark; the chevron side opens style and theme choices.
        int themePressX = -1;
        _themeButton.MouseDown += (_, e) => themePressX = e.Button == MouseButtons.Left ? e.X : -1;
        _themeButton.MouseUp += (_, e) => { if (e.Button == MouseButtons.Right) ShowThemeMenu(); };
        _themeButton.Click += (_, _) =>
        {
            bool chevron = themePressX >= _themeButton.Width - Dpi(16);
            themePressX = -1;
            if (chevron) ShowThemeMenu(); else ChooseTheme(!_theme.IsDark);
        };
        _themeButton.KeyDown += (_, e) => { if (e.KeyCode is Keys.Down or Keys.Apps) { ShowThemeMenu(); e.Handled = true; } };
        _themeButton.Overlay = DrawThemeChevron;
        _toolbar.Controls.Add(_themeButton);
        _menuButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _menuButton.Click += ShowMenu;
        _toolbar.Controls.Add(_menuButton);
        LayoutToolbar();

        _board.Resize += (_, _) => LayoutCards();
        _board.Scroll += (_, _) => _darkScrollBar.Invalidate();
        _board.Layout += (_, _) => UpdateDashboardScrollBar();
        Resize += (_, _) =>
        {
            _menuButton.Left = _toolbar.ClientSize.Width - _menuButton.Width - Dpi(10);
            _themeButton.Visible = _toolbar.ClientSize.Width >= Dpi(520);
            UpdatePingLogFit();
            LayoutCards();
        };

        _settings = settings.Normalized();
        _settingsPath = settingsPath;
        // Keyboard users start in the toolbar (Add Host), then move into the monitors.
        _toolbar.TabIndex = 0;
        _dashboardViewport.TabIndex = 1;
        _pingLog.TabIndex = 2;
        _addButton.AccessibleDescription = "Adds a new monitor. Shortcut Ctrl+N.";
        _menuButton.AccessibleName = "More options";
        _menuButton.AccessibleDescription = "Tools, import and export, theme, settings and About.";
        _style = _settings.Style;
        _pingLog.SetUserOpen(_settings.PingLogOpen);
        _pingLog.UserToggled += open => { if (open != _settings.PingLogOpen) PersistSettings(_settings with { PingLogOpen = open }); };
        UpdatePingLogFit();
        ApplyTheme(Themes.For(_style, _settings.DarkTheme));
        AddCard(false);
        AddCard(false);
        Shown += async (_, _) =>
        {
            LayoutToolbar();
            LayoutCards();
            ReadLibrary();
            await CheckForUpdatesAsync(showNoUpdateMessage: false);
        };
        FormClosing += FinishLoggingOnClose;
        FormClosed += (_, _) =>
        {
            _lifetimeCancellation.Cancel();
            _lifetimeCancellation.Dispose();
        };
    }

    private int Dpi(int logical) => (int)Math.Round(logical * DeviceDpi / 96d);

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        MinimumSize = new Size(Dpi(420), Dpi(330));
        Size workArea = Screen.FromControl(this).WorkingArea.Size;
        ClientSize = new Size(
            Math.Min(Dpi(StartupWidth), Math.Max(1, workArea.Width - (Width - ClientSize.Width))),
            Math.Min(Dpi(StartupHeight), Math.Max(1, workArea.Height - (Height - ClientSize.Height))));
        // Every launch opens at this size, centred on the screen it opens on.
        if (StartPosition == FormStartPosition.CenterScreen) CenterToScreen();
    }

    // The ping log is part of the Modern style. Short windows give its space to the monitors:
    // under 520 px it folds to its header, under 340 px it steps aside entirely.
    private bool _fittingLog;
    private void UpdatePingLogFit()
    {
        int logicalHeight = ClientSize.Height * 96 / Math.Max(96, DeviceDpi);
        _pingLog.SetPresent(_style == VisualStyle.Modern && logicalHeight >= 340);
        // Open by default, taking about a quarter of the window from the cards (3 to 6 lines).
        _pingLog.SetVisibleLines(Math.Clamp((int)((logicalHeight * .28f - 46) / 17), 3, 6));
        // It folds to its header only when keeping it open would make the monitors scroll.
        int docked = _hosts.All.Count(host => host.Window is null);
        int rows = _sideBySide || docked == 0 ? 1 : (docked + Math.Max(1, Math.Min(_layoutColumns, docked)) - 1) / Math.Max(1, Math.Min(_layoutColumns, docked));
        float cardRoom = logicalHeight - _toolbar.Height * 96f / Math.Max(96, DeviceDpi) - _pingLog.ExpandedHeight;
        _pingLog.AutoFit(logicalHeight >= 340 && cardRoom >= rows * MonitorCard.MinimumDashboardHeight + rows - 1);
        // A height change made inside a layout pass can be dropped; re-dock if the pieces no longer add up.
        if (!_fittingLog && _toolbar.Height + _dashboardViewport.Height + _pingLog.Height != ClientSize.Height)
        {
            _fittingLog = true;
            try { PerformLayout(); }
            finally { _fittingLog = false; }
        }
    }

    private void LayoutToolbar()
    {
        _toolbar.Height = Dpi(42);
        int top = Dpi(7);
        int height = Dpi(28);
        _addButton.SetBounds(Dpi(12), top, Dpi(98), height);
        _columnsButton.SetBounds(Dpi(118), top, Dpi(40), height);
        _bulkButton.SetBounds(Dpi(164), top, Dpi(124), height);
        _themeButton.SetBounds(Dpi(294), top, Dpi(48), height);
        _themeButton.Padding = new Padding(0, 0, Dpi(14), 0);
        // On a narrow window the theme button steps aside; the ••• menu has the same choices.
        _themeButton.Visible = _toolbar.ClientSize.Width >= Dpi(520);
        _menuButton.SetBounds(_toolbar.ClientSize.Width - Dpi(40), top, Dpi(30), height);
        _toolbar.Invalidate();
    }

    // Live fleet health in the toolbar: how many monitors answer, fail or wait.
    private void DrawFleetSummary(Graphics g)
    {
        var statuses = _hosts.All.Select(host => host.Card.Status).Where(status => status.Length != 0).ToArray();
        if (statuses.Length == 0) return;
        int up = statuses.Count(status => status == "Online");
        int down = statuses.Count(status => status == "Offline");
        int paused = statuses.Count(status => status == "Paused");
        var parts = new List<(string Text, Color Color)>
        {
            ($"{up} up", _theme.Online),
            ($"{down} down", down > 0 ? _theme.Offline : _theme.Muted)
        };
        if (paused > 0) parts.Add(($"{paused} paused", _theme.Muted));

        using var font = Typography.Interface(9f, FontStyle.Bold);
        const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
        int dot = Dpi(7), gap = Dpi(6), spacing = Dpi(14), padding = Dpi(12);
        int[] widths = parts.Select(part => TextRenderer.MeasureText(g, part.Text, font, Size.Empty, flags).Width).ToArray();
        int contentWidth = widths.Sum() + parts.Count * (dot + gap) + (parts.Count - 1) * spacing;
        int right = _menuButton.Left - Dpi(10);
        int left = right - contentWidth - 2 * padding;
        if (left < (_themeButton.Visible ? _themeButton.Right : _bulkButton.Right) + Dpi(12)) return;

        int top = _menuButton.Top, height = _menuButton.Height;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        bool highContrast = SystemInformation.HighContrast;
        using (var capsule = DrawingTools.Rounded(new RectangleF(left, top, right - left, height), height / 2f))
        using (var fill = new SolidBrush(highContrast ? SystemColors.Window : DrawingTools.Mix(_theme.Toolbar, down > 0 ? _theme.Offline : _theme.Online, .07f)))
        using (var edge = new Pen(highContrast ? SystemColors.WindowText : DrawingTools.Mix(_theme.Toolbar, down > 0 ? _theme.Offline : _theme.Online, .22f)))
        {
            g.FillPath(fill, capsule);
            g.DrawPath(edge, capsule);
        }
        int x = left + padding;
        for (int i = 0; i < parts.Count; i++)
        {
            Color color = highContrast ? SystemColors.WindowText : parts[i].Color;
            using (var mark = new SolidBrush(color))
                g.FillEllipse(mark, x, top + (height - dot) / 2f, dot, dot);
            x += dot + gap;
            TextRenderer.DrawText(g, parts[i].Text, font, new Rectangle(x, top, widths[i] + Dpi(2), height), color, flags);
            x += widths[i] + spacing;
        }
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        LayoutToolbar();
        LayoutCards();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTitleBarTheme();
    }

    private void ApplyTitleBarTheme()
        => ApplyTitleBarTheme(this);

    private void ApplyTitleBarTheme(Form window)
    {
        if (!window.IsHandleCreated) return;
        bool dark = _theme.IsDark;
        int enabled = dark ? 1 : 0;
        int captionColor = ColorTranslator.ToWin32(dark ? _theme.Toolbar : Color.White);
        int captionTextColor = ColorTranslator.ToWin32(dark ? _theme.Foreground : Color.FromArgb(12, 25, 43));
        try
        {
            if (DwmSetWindowAttribute(window.Handle, 20, ref enabled, sizeof(int)) != 0)
                DwmSetWindowAttribute(window.Handle, 19, ref enabled, sizeof(int));
            DwmSetWindowAttribute(window.Handle, 35, ref captionColor, sizeof(int));
            DwmSetWindowAttribute(window.Handle, 36, ref captionTextColor, sizeof(int));
        }
        catch { }
    }

    private void ConfigureButton(PillButton button, string glyph, string text, bool primary)
    {
        button.Glyph = glyph;
        button.Text = text;
        button.Font = Typography.Interface(9.5f);
        button.FillColor = primary ? _theme.Accent : DrawingTools.Mix(_theme.Toolbar, _theme.Accent, .06f);
        button.HoverColor = primary ? _theme.AccentHover : DrawingTools.Mix(_theme.Toolbar, _theme.Accent, .13f);
        button.TextColor = primary ? Color.White : _theme.Foreground;
        button.BackColor = _theme.Toolbar;
        button.CornerRadius = _style == VisualStyle.Native ? 4 : null;
    }

    private void AddCard(bool focus, HostDefinition? definition = null)
    {
        if (focus && _hosts.All.Length >= 64)
        {
            MessageBox.Show(this, "The dashboard can hold up to 64 monitors.", "Add Host",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var card = new MonitorCard(_theme);
        RegisterCard(card);
        if (definition is not null) card.LoadDefinition(definition);
        else card.ApplyDefaults(_settings.DefaultIntervalSeconds, _settings.DefaultTimeoutMs);
        LayoutCards();
        if (focus)
        {
            _board.ScrollControlIntoView(card);
            _darkScrollBar.Invalidate();
            card.FocusAddress();
        }
    }

    internal void RegisterCard(MonitorCard card)
    {
        _hosts.VerifyAccess();
        if (_hostsClosed) throw new ObjectDisposedException(nameof(MainForm));
        _hosts.Add(card);
        card.ResolveAlias = ResolveMonitorAlias;
        card.SampleAccepted += OnMonitorSample;
        card.StatusChanged += OnCardStatusChanged;
        card.RemoveRequested += RemoveCard;
        card.PopOutRequested += PopOutCard;
        card.Disposed += CardDisposed;
        card.SetTheme(_theme);
        card.SetVisualStyle(_style);
        _board.Controls.Add(card);
    }

    private void RemoveCard(MonitorCard card)
    {
        if (_hosts.Find(card) is null) return;
        if (_hosts.All.Length <= 2)
        {
            card.ClearMonitor();
            return;
        }
        RemoveOwnedCard(card);
        LayoutCards();
    }

    private void PopOutCard(MonitorCard card)
    {
        var host = _hosts.Find(card);
        if (host is null || host.Window is not null || _hostsClosed) return;
        var popup = new DetachedMonitorWindow();
        // Declare sizes in 96-DPI units, then let ResumeLayout apply DPI scaling once.
        popup.SuspendLayout();
        popup.Text = string.IsNullOrWhiteSpace(card.Address) ? "Netping Pro — Monitor" : $"Netping Pro — {card.Address}";
        popup.StartPosition = FormStartPosition.CenterScreen;
        bool modern = _style == VisualStyle.Modern;
        popup.ClientSize = new Size(520, modern ? 620 : 500);
        popup.MinimumSize = new Size(380, 300);
        popup.BackColor = _theme.Background;
        popup.Font = Font;
        popup.Icon = Icon;
        popup.ShowInTaskbar = true;
        popup.AutoScaleDimensions = new SizeF(96, 96);
        popup.AutoScaleMode = AutoScaleMode.Dpi;
        popup.ResumeLayout(false);
        host.Window = popup;
        _board.Controls.Remove(card);
        card.Parent = popup;
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(12);
        card.SetDetached(true);
        popup.ReturnToDashboard = () => ReattachCard(card);
        popup.RefreshTitleBar = () => ApplyTitleBarTheme(popup);
        popup.Controls.Add(card);
        // The log follows its monitor: recent replies move into the window and leave the main log
        // until the monitor docks back.
        var log = new PingLogPanel { Dock = DockStyle.Bottom };
        log.ApplyTheme(_theme);
        log.Seed(_pingLog.LinesFrom(card));
        popup.PingLog = log;
        popup.Controls.Add(log);
        FitPopupLog(popup);
        popup.Resize += (_, _) => FitPopupLog(popup);
        _pingLog.SetSourceHidden(card, true);
        popup.Show();
        popup.Activate();
        LayoutCards();
    }

    // Same rules as the main log, scaled to the smaller window: Modern only, folded to its
    // header when the window is short.
    private void FitPopupLog(DetachedMonitorWindow popup)
    {
        if (popup.PingLog is not { } log) return;
        float logicalHeight = popup.ClientSize.Height * 96f / popup.DeviceDpi;
        log.SetPresent(_style == VisualStyle.Modern && logicalHeight >= 300);
        log.SetVisibleLines(Math.Clamp((int)((logicalHeight * .28f - 46) / 17), 3, 6));
        log.AutoFit(logicalHeight >= 340);
    }

    private void ReattachCard(MonitorCard card)
    {
        var host = _hosts.Find(card);
        if (host?.Window is not { } popup) return;
        _pingLog.SetSourceHidden(card, false);
        popup.PingLog = null;
        popup.ReturnToDashboard = null;
        popup.RefreshTitleBar = null;
        host.Window = null;
        popup.TopMost = false;
        popup.Controls.Remove(card);
        card.Dock = DockStyle.None;
        card.SetDetached(false);
        card.SetTheme(_theme);
        card.SetVisualStyle(_style);
        _board.Controls.Add(card);
        LayoutCards();
    }

    private void OnCardStatusChanged() { if (!_hostsClosed) _toolbar.Invalidate(); }

    private void CardDisposed(object? sender, EventArgs e)
    {
        if (sender is MonitorCard card) RemoveOwnedCard(card);
    }

    private void RemoveOwnedCard(MonitorCard card)
    {
        var host = _hosts.Find(card);
        if (host is null) return;
        _hosts.Remove(host);
        card.SampleAccepted -= OnMonitorSample;
        card.StatusChanged -= OnCardStatusChanged;
        card.ResolveAlias = static input => input;
        card.RemoveRequested -= RemoveCard;
        card.PopOutRequested -= PopOutCard;
        card.Disposed -= CardDisposed;
        if (host.Window is { } popup)
        {
            host.Window = null;
            _pingLog.SetSourceHidden(card, false);
            popup.PingLog = null;
            popup.ReturnToDashboard = null;
            popup.RefreshTitleBar = null;
            popup.Controls.Remove(card);
            popup.Dispose();
        }
        _board.Controls.Remove(card);
        card.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_hostsClosed)
        {
            _hosts.VerifyAccess();
            _hostsClosed = true;
            _toolsLifetime.Cancel();
            _toolsLifetime.Dispose();
            _probeLog?.Stop();
            _alertPopup.Dispose();
            _statusToast.Dispose();
            _dashboardMenu?.Dispose();
            _columnMenu?.Dispose();
            foreach (var host in _hosts.All) RemoveOwnedCard(host.Card);
        }
        base.Dispose(disposing);
    }

    private void LayoutCards()
    {
        if (_layingOutCards) return;
        UpdatePingLogFit();
        _layingOutCards = true;
        _board.SuspendLayout();
        try
        {
            var cards = _cards;
            if (cards.Count == 0)
            {
                if (!_sideBySide) _board.AutoScrollMinSize = Size.Empty;
                return;
            }
            if (_board.ClientSize.Width < 20) return;

            int divider = Dpi(1);
            int minimumWidth = Dpi(320);
            int minimumHeight = Dpi(MonitorCard.MinimumDashboardHeight);
            if (_sideBySide)
            {
                LayoutSideBySide(cards, divider);
                return;
            }
            int scrollbar = SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi);
            int viewportWidth = _board.ClientSize.Width + (_board.VerticalScroll.Visible ? scrollbar : 0);
            int viewportHeight = _dashboardViewport.ClientSize.Height;

            int ColumnsFor(int width) => Math.Min(Math.Min(_layoutColumns, cards.Count),
                Math.Max(1, (width + divider) / (minimumWidth + divider)));
            int columns = ColumnsFor(viewportWidth);
            int rows = (cards.Count + columns - 1) / columns;
            if (rows * minimumHeight + (rows - 1) * divider > viewportHeight)
            {
                viewportWidth = Math.Max(1, viewportWidth - scrollbar);
                columns = ColumnsFor(viewportWidth);
                rows = (cards.Count + columns - 1) / columns;
            }

            int tileWidth = viewportWidth - (columns - 1) * divider;
            int tileHeight = Math.Max(rows * minimumHeight, viewportHeight - (rows - 1) * divider);
            _board.AutoScrollMinSize = new Size(0, tileHeight + (rows - 1) * divider);
            Point scroll = _board.AutoScrollPosition;
            for (int i = 0; i < cards.Count; i++)
            {
                int row = i / columns;
                int column = i % columns;
                int left = column * tileWidth / columns;
                int top = row * tileHeight / rows;
                cards[i].SetBounds(left + column * divider + scroll.X, top + row * divider + scroll.Y,
                    (column + 1) * tileWidth / columns - left, (row + 1) * tileHeight / rows - top);
            }
            // Tiles that fit exactly can leave scrollbars from an earlier layout behind;
            // recomputing them from the final bounds removes a stray horizontal bar.
            bool overflow = tileHeight + (rows - 1) * divider > viewportHeight;
            if (!overflow && (_board.HorizontalScroll.Visible || _board.VerticalScroll.Visible))
            {
                _board.AutoScroll = false;
                _board.AutoScroll = true;
            }
        }
        finally
        {
            _board.ResumeLayout(true);
            _layingOutCards = false;
            UpdateDashboardScrollBar();
            _toolbar.Invalidate();
        }
    }

    private void LayoutSideBySide(List<MonitorCard> cards, int divider)
    {
        Size viewport = _dashboardViewport.ClientSize;
        divider = Math.Min(divider, Math.Max(0, (viewport.Width - cards.Count) / Math.Max(1, cards.Count - 1)));
        int gaps = (cards.Count - 1) * divider;
        int widths = Math.Max(0, viewport.Width - gaps);
        for (int i = 0; i < cards.Count; i++)
        {
            int left = i * widths / cards.Count;
            cards[i].SetBounds(left + i * divider, 0, (i + 1) * widths / cards.Count - left, viewport.Height);
        }
    }

    private void UpdateDashboardScrollBar()
    {
        bool dark = _theme.IsDark && !SystemInformation.HighContrast;
        bool enabled = dark && _board.VerticalScroll.Visible;
        if (enabled)
        {
            int width = Math.Max(1, _dashboardViewport.ClientSize.Width - _board.ClientSize.Width);
            _darkScrollBar.SetBounds(_dashboardViewport.ClientSize.Width - width, 0, width, _board.ClientSize.Height);
            _darkScrollBar.Invalidate();
        }
        _darkScrollBar.Visible = enabled;
    }

    private void ShowColumnMenu(object? sender, EventArgs e)
    {
        _columnMenu?.Dispose();
        var menu = _columnMenu = new ContextMenuStrip { Font = Typography.Interface(9.5f) };
        for (int count = 1; count <= 4; count++)
        {
            int columns = count;
            var item = new ToolStripMenuItem(columns == 1 ? "1 column · vertical stack" : $"{columns} columns")
                { Checked = !_sideBySide && _layoutColumns == columns };
            item.Click += (_, _) => SetLayoutColumns(columns);
            menu.Items.Add(item);
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Side by side · single row", null, (_, _) => UseSideBySide())
            { Checked = _sideBySide });
        MenuGlyphs.Style(menu, _theme);
        menu.Show(_columnsButton, new Point(0, _columnsButton.Height + Dpi(4)));
    }

    private ColumnsFlyout? _columnFlyout;
    private LayoutChoice CurrentLayout => _sideBySide ? ColumnsFlyout.Choices[^1] : ColumnsFlyout.Choices.FirstOrDefault(c => !c.SideBySide && c.Columns == _layoutColumns, ColumnsFlyout.Choices[1]);

    private void ShowColumnFlyout()
    {
        if (_columnFlyout is { IsDisposed: false }) return;
        var flyout = _columnFlyout = new ColumnsFlyout(_theme, CurrentLayout, ChooseLayout,
            () => _columnsButton.IsDisposed ? Rectangle.Empty : _columnsButton.RectangleToScreen(_columnsButton.ClientRectangle), DeviceDpi / 96f);
        _toolbarTips.Hide(_columnsButton);
        // The flyout touches the button so there is no gap to cross.
        var anchor = _columnsButton.PointToScreen(new Point(0, _columnsButton.Height));
        var area = Screen.FromControl(this).WorkingArea;
        flyout.PlacePanel(new Point(Math.Clamp(anchor.X, area.Left, Math.Max(area.Left, area.Right - flyout.PanelBounds.Width)), anchor.Y));
        flyout.FormClosed += (_, _) => { if (ReferenceEquals(_columnFlyout, flyout)) _columnFlyout = null; flyout.Dispose(); };
        flyout.Show(this);
    }

    private void ChooseLayout(LayoutChoice choice)
    {
        if (choice == CurrentLayout) return;
        CrossFade.Run(this, () => { if (choice.SideBySide) UseSideBySide(); else SetLayoutColumns(choice.Columns); });
        _columnsButton.Invalidate();
    }

    // The Columns button is a small picture of the current layout.
    private void DrawColumnsIcon(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = DeviceDpi / 96f;
        var area = new RectangleF((_columnsButton.Width - 18 * s) / 2, (_columnsButton.Height - 13 * s) / 2, 18 * s, 13 * s);
        LayoutGlyph.Draw(g, area, CurrentLayout, _theme.Foreground, 1.6f * s);
    }

    private void SetLayoutColumns(int columns)
    {
        _columnsButton.Invalidate();
        if (_sideBySide) _board.AutoScrollPosition = Point.Empty;
        _sideBySide = false;
        _board.AutoScroll = true;
        _layoutColumns = columns;
        LayoutCards();
    }

    private void UseSideBySide()
    {
        if (_sideBySide) return;
        _columnsButton.Invalidate();
        _board.AutoScrollPosition = Point.Empty;
        _sideBySide = true;
        _board.AutoScrollMinSize = Size.Empty;
        _board.AutoScroll = false;
        LayoutCards();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && _columnFlyout is { IsDisposed: false } flyout) { flyout.BeginClose(); return true; }
        switch (keyData)
        {
            case Keys.F5:
                ToggleAllMonitors();
                return true;
            case Keys.Control | Keys.N:
                AddCard(true);
                return true;
            case Keys.Control | Keys.Oemcomma:
                ShowAppSettings();
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    private void ToggleAllMonitors()
    {
        var cards = _hosts.All.Select(host => host.Card).ToArray();
        bool pause = cards.Any(card => card.IsMonitoring);
        foreach (var card in cards)
        {
            if (pause)
            {
                if (card.IsMonitoring) card.SetPaused(true);
            }
            else
                card.StartConfiguredMonitor();
        }
    }

    private void ShowMenu(object? sender, EventArgs e)
    {
        _dashboardMenu?.Dispose();
        var menu = _dashboardMenu = new ContextMenuStrip { Font = Typography.Interface(9.5f) };
        AddToolMenuItems(menu);
        menu.Items.Add("Import host list…", null, (_, _) => ImportHosts()).Tag = "\uE8B5";
        menu.Items.Add("Export host list…", null, (_, _) => ExportHosts()).Tag = "\uEDE1";
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Light theme", null, (_, _) => ChooseTheme(dark: false)) { Tag = "\uE706", Checked = !_theme.IsDark });
        menu.Items.Add(new ToolStripMenuItem("Dark theme", null, (_, _) => ChooseTheme(dark: true)) { Tag = "\uE708", Checked = _theme.IsDark });
        var styles = new ToolStripMenuItem("Visual style") { Tag = "\uE790" };
        foreach (var item in StyleMenuItems()) styles.DropDownItems.Add(item);
        menu.Items.Add(styles);
        menu.Items.Add("Settings…", null, (_, _) => ShowAppSettings()).Tag = "\uE713";
        menu.Items.Add(new ToolStripSeparator());
        if (DistributionChannel.AllowsGitHubUpdates)
            menu.Items.Add("Check for updates…", null, async (_, _) =>
                await CheckForUpdatesAsync(showNoUpdateMessage: true)).Tag = "\uE895";
        else
            menu.Items.Add(new ToolStripMenuItem("Updates managed by Microsoft Store") { Enabled = false, Tag = "\uE719" });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("About Netping Pro", null, (_, _) =>
        {
            using var about = new AboutDialog(_theme, Icon);
            about.ShowDialog(this);
        }).Tag = "\uE946";
        MenuGlyphs.Style(menu, _theme);
        // Align the menu's right edge with the button so it opens inward from the window edge.
        menu.Show(_menuButton, new Point(_menuButton.Width - menu.PreferredSize.Width, _menuButton.Height + Dpi(4)));
    }

    private async Task CheckForUpdatesAsync(bool showNoUpdateMessage)
    {
        if (!DistributionChannel.AllowsGitHubUpdates) return;
        if (_updateCheckRunning)
        {
            if (showNoUpdateMessage)
                MessageBox.Show(this, "An update check is already running.", "Netping Pro updates",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _updateCheckRunning = true;
        try
        {
            UpdateCheckResult result = await UpdateChecker.CheckAsync(_lifetimeCancellation.Token);

            if (IsDisposed || Disposing) return;
            if (result.IsUpdateAvailable)
            {
                DialogResult download = MessageBox.Show(this,
                    $"Netping Pro {result.LatestVersionText} is available.\n" +
                    $"You are currently using {UpdateChecker.CurrentVersionText}.\n\n" +
                    "Download the update now? You can review the download progress and choose when to install.",
                    "Netping Pro update available", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (download == DialogResult.Yes)
                {
                    using var updater = new UpdateDownloadDialog(result, _theme);
                    updater.ShowDialog(this);
                    if (updater.InstallRequested) Application.Exit();
                }
            }
            else if (showNoUpdateMessage)
            {
                MessageBox.Show(this,
                    $"Netping Pro {UpdateChecker.CurrentVersionText} is up to date.\n" +
                    $"The latest public release is {result.LatestVersionText}.",
                    "Netping Pro updates", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (OperationCanceledException) when (_lifetimeCancellation.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            if (showNoUpdateMessage && !IsDisposed && !Disposing)
            {
                MessageBox.Show(this,
                    "Netping Pro could not check GitHub Releases. Please verify your internet connection and try again.\n\n" +
                    ex.Message,
                    "Update check failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        finally
        {
            _updateCheckRunning = false;
        }
    }

    private void ExportHosts()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Export Netping Pro hosts",
            Filter = "Netping Pro host list (*.json)|*.json|Excel workbook (*.xlsx)|*.xlsx|Text file (*.txt)|*.txt",
            FileName = "netping-hosts"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var definitions = _hosts.All.Select(host => host.Card.GetDefinition()).
            Where(item => !string.IsNullOrWhiteSpace(item.Address)).ToArray();
        string? temporaryPath = null;
        try
        {
            string destination = Path.GetFullPath(dialog.FileName);
            string stagingPath = Path.Combine(Path.GetDirectoryName(destination)!, $".netping-{Guid.NewGuid():N}.tmp");
            using (var output = new FileStream(stagingPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                temporaryPath = stagingPath;
                HostFiles.Export(output, definitions, Path.GetExtension(destination));
                output.Flush(flushToDisk: true);
            }
            if (File.Exists(destination))
                File.Replace(stagingPath, destination, destinationBackupFileName: null);
            else
                File.Move(stagingPath, destination);
            temporaryPath = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Could not save the host list. Check that the destination is writable and try again.",
                "Export failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (temporaryPath is not null)
            {
                try { File.Delete(temporaryPath); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
    }

    private void ImportHosts()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Import Netping Pro hosts",
            Filter = "Supported host files (*.json;*.docx;*.xlsx;*.txt)|*.json;*.docx;*.xlsx;*.txt|Netping Pro host list (*.json)|*.json|Word document (*.docx)|*.docx|Excel workbook (*.xlsx)|*.xlsx|Text file (*.txt)|*.txt"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            string extension = Path.GetExtension(dialog.FileName);
            if (!extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                using var document = File.OpenRead(dialog.FileName);
                AppendScannedHosts(HostFiles.ScanAddresses(document, extension));
                return;
            }
            const int maxHostListBytes = 1024 * 1024;
            using var input = new FileStream(dialog.FileName, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (input.Length > maxHostListBytes)
                throw new InvalidDataException("A host list file can be at most 1 MiB. The current session was not changed.");
            using var reader = new StreamReader(input);
            var definitions = JsonSerializer.Deserialize<HostDefinition[]>(reader.ReadToEnd()) ?? [];
            if (definitions.Length == 0) throw new InvalidDataException("The file contains no hosts.");
            if (definitions.Length > 64) throw new InvalidDataException("A host list can contain at most 64 hosts. The current session was not changed.");
            foreach (var definition in definitions)
            {
                if (!MonitorLibrary.ValidDefinition(definition))
                    throw new InvalidDataException("Each host must have a valid hostname or IP address, an interval of 1–60 seconds, and a timeout of 100–5000 milliseconds. The current session was not changed.");
            }
            ReplaceHosts(definitions);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not import the host list.\n\n{ex.Message}",
                "Import failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ReplaceHosts(IEnumerable<HostDefinition> definitions)
    {
        foreach (var host in _hosts.All) RemoveOwnedCard(host.Card);
        _board.AutoScrollPosition = Point.Empty;
        foreach (var definition in definitions) AddCard(false, definition);
        while (_cards.Count < 2) AddCard(false);
        LayoutCards();
    }

    private void AppendScannedHosts(string[] addresses)
    {
        if (addresses.Length == 0) throw new InvalidDataException("No IPv4 or IPv6 addresses were found.");
        var owned = _hosts.All;
        var existing = owned.Select(host => host.Card.GetFavoriteDefinition().Address)
            .Where(address => System.Net.IPAddress.TryParse(address, out _))
            .Select(address => System.Net.IPAddress.Parse(address).ToString())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var additional = addresses.Where(address => !existing.Contains(address)).ToArray();
        if (additional.Length == 0)
        {
            MessageBox.Show(this, "All detected IP addresses are already in the monitor list.",
                "Scan complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var empty = new Queue<MonitorCard>(owned.Where(host => host.Window is null &&
            host.Card.Address.Length == 0 && host.Card.GetFavoriteDefinition().Address.Length == 0).Select(host => host.Card));
        if (owned.Length + Math.Max(0, additional.Length - empty.Count) > 64)
            throw new InvalidDataException("The detected addresses would exceed the 64-host limit. No hosts were added.");
        foreach (string address in additional)
        {
            var definition = new HostDefinition(address, _settings.DefaultIntervalSeconds, _settings.DefaultTimeoutMs, true);
            if (empty.TryDequeue(out var card)) card.LoadDefinition(definition);
            else AddCard(false, definition);
        }
        LayoutCards();
    }

    private void ApplyTheme(AppTheme theme)
    {
        _hosts.VerifyAccess();
        _theme = theme;
        ApplyTitleBarTheme();
        BackColor = theme.Background;
        _toolbar.BackColor = theme.Toolbar;
        _board.BackColor = theme.Background;
        _darkScrollBar.BackColor = theme.Toolbar;
        _darkScrollBar.ForeColor = theme.Muted;
        _statusToast.ApplyTheme(theme);
        _pingLog.ApplyTheme(theme);
        UpdateDashboardScrollBar();
        ConfigureButton(_addButton, "+", "Add Host", true);
        ConfigureButton(_columnsButton, "", "", false);
        _columnsButton.AccessibleName = "Columns";
        _columnsButton.AccessibleDescription = "Choose how many columns the monitors use. Hover to preview the layouts; Enter opens the list.";
        ConfigureButton(_bulkButton, "", "Start / pause all", false);
        _addButton.TabTint = _columnsButton.TabTint = _bulkButton.TabTint = null;

        ConfigureButton(_menuButton, "", "•••", false);
        ConfigureButton(_themeButton, theme.IsDark ? "\uE708" : "\uE706", "", false);
        _themeButton.AccessibleName = theme.IsDark ? "Switch to light theme" : "Switch to dark theme";
        _themeButton.AccessibleDescription = "Click to switch theme. The arrow, right-click or Down arrow opens visual style choices.";
        _toolbarTips.SetToolTip(_themeButton, (theme.IsDark ? "Switch to light theme" : "Switch to dark theme") + " \u00B7 arrow for styles");
        foreach (var host in _hosts.All)
        {
            host.Card.SetTheme(theme);
            if (host.Window is { } popup)
            {
                popup.BackColor = theme.Background;
                popup.PingLog?.ApplyTheme(theme);
                FitPopupLog(popup);
                ApplyTitleBarTheme(popup);
                popup.Invalidate(true);
            }
        }
        _toolbar.Invalidate();
        _board.Invalidate(true);
    }
}

internal sealed record HostDefinition(string Address, int IntervalSeconds, int TimeoutMs, bool Paused);
internal sealed record PingEvent(DateTime Time, bool Success, long Latency);

internal sealed class HostSettingsDialog : Form
{
    private readonly NumericUpDown _interval = new() { Minimum = 1, Maximum = 60, Width = 150 };
    private readonly NumericUpDown _timeout = new() { Minimum = 100, Maximum = 5000, Increment = 100, Width = 150 };
    private readonly CheckBox _paused = new() { Text = "Pause this monitor", AutoSize = true };

    public int IntervalSeconds => (int)_interval.Value;
    public int TimeoutMs => (int)_timeout.Value;
    public bool Paused => _paused.Checked;

    public HostSettingsDialog(AppTheme theme, int interval, int timeout, bool paused)
    {
        SuspendLayout();
        Text = "Monitor settings";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(480, 290);
        BackColor = theme.Background;
        ForeColor = theme.Foreground;
        Font = Typography.Interface(9.5f);

        var title = new Label
        {
            Text = "Monitor settings",
            Font = Typography.Royal(18f),
            ForeColor = theme.Foreground,
            BackColor = theme.Background,
            AutoSize = true,
            Location = new Point(28, 24)
        };
        var caption = new Label
        {
            Text = "Tune one host without affecting the other monitors.",
            ForeColor = theme.Muted,
            BackColor = theme.Background,
            AutoSize = true,
            Location = new Point(30, 59)
        };
        Controls.Add(title);
        Controls.Add(caption);

        AddField("Ping interval", "seconds", _interval, 98, theme);
        AddField("Timeout", "milliseconds", _timeout, 145, theme);
        _interval.Value = Math.Clamp(interval, 1, 60);
        _timeout.Value = Math.Clamp(timeout, 100, 5000);
        _interval.Font = _timeout.Font = Typography.Interface(9.5f);
        _interval.BackColor = _timeout.BackColor = theme.Input;
        _interval.ForeColor = _timeout.ForeColor = theme.Foreground;

        _paused.Checked = paused;
        _paused.Location = new Point(31, 198);
        _paused.BackColor = theme.Background;
        _paused.ForeColor = theme.Foreground;
        Controls.Add(_paused);

        var cancel = new PillButton
        {
            Text = "Cancel", Font = Typography.Interface(9.5f),
            FillColor = DrawingTools.Mix(theme.Card, theme.Accent, .06f),
            HoverColor = DrawingTools.Mix(theme.Card, theme.Accent, .13f),
            TextColor = theme.Foreground, BackColor = theme.Background,
            DialogResult = DialogResult.Cancel
        };
        cancel.SetBounds(264, 238, 88, 36);
        Controls.Add(cancel);

        var save = new PillButton
        {
            Text = "Save", Glyph = "✓", Font = Typography.Interface(9.5f),
            FillColor = theme.Accent, HoverColor = theme.AccentHover,
            TextColor = Color.White, BackColor = theme.Background,
            DialogResult = DialogResult.OK
        };
        save.SetBounds(362, 238, 88, 36);
        Controls.Add(save);
        AcceptButton = save;
        CancelButton = cancel;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(false);
    }

    private void AddField(string label, string suffix, NumericUpDown field, int y, AppTheme theme)
    {
        var name = new Label
        {
            Text = label, AutoSize = true, Location = new Point(30, y + 7),
            ForeColor = theme.Foreground, BackColor = theme.Background,
            Font = Typography.Interface(9.5f)
        };
        field.Location = new Point(177, y + 2);
        var unit = new Label
        {
            Text = suffix, AutoSize = true, Location = new Point(333, y + 7),
            ForeColor = theme.Muted, BackColor = theme.Background
        };
        Controls.Add(name);
        Controls.Add(field);
        Controls.Add(unit);
    }
}

internal sealed class MonitorCard : Control, IFrameAnimated
{
    internal const int MinimumDashboardHeight = 120;
    // Owner drawing uses 96-DPI coordinates; child HWNDs use physical pixels.
    private int LogicalWidth => (int)Math.Round(Width * 96d / DeviceDpi);
    private int LogicalHeight => (int)Math.Round(Height * 96d / DeviceDpi);
    private bool CompactFooter => LogicalWidth < 360 || LogicalHeight < 145;
    private bool StackedFooter => LogicalWidth < 236;
    private bool StatusStrip => LogicalWidth < 96;
    private readonly Font _addressFont = Typography.Interface(11f);
    private readonly Font _actionFont = Typography.Interface(9.5f);
    private readonly Font _compactAddressFont = Typography.Interface(9.5f);
    private readonly Font _compactActionFont = Typography.Interface(8.5f);
    private int Dpi(int logical) => (int)Math.Round(logical * DeviceDpi / 96d);
    private static Font PaintRoyal(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI Variable Display", size * 96f / 72f, style, GraphicsUnit.Pixel);
    private static Font PaintInterface(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI Variable Text", size * 96f / 72f, style, GraphicsUnit.Pixel);

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        PositionChildren();
        Invalidate();
    }

    private readonly TextBox _address = new();
    private readonly PillButton _pingButton = new();
    private readonly PillButton _pauseButton = new() { Visible = false };
    private readonly CardActionButton _removeButton = new() { Kind = CardActionKind.Close, AccessibleName = "Remove monitor" };
    private readonly CardActionButton _popButton = new() { Kind = CardActionKind.PopOut, AccessibleName = "Open monitor in a separate window" };
    private readonly CardActionButton _settingsButton = new() { Kind = CardActionKind.Settings, AccessibleName = "Monitor settings" };
    private readonly ToolTip _toolTips = new()
    {
        InitialDelay = 320,
        ReshowDelay = 100,
        AutoPopDelay = 5000,
        ShowAlways = true
    };
    private readonly MonitorSession _session;
    private readonly System.Windows.Forms.Timer _responseAnimationTimer = new() { Interval = 250 };
    private readonly System.Diagnostics.Stopwatch _animationClock = System.Diagnostics.Stopwatch.StartNew();
    private double _lastEventAnimationSeconds = double.NegativeInfinity;
    private IReadOnlyList<PingEvent> _events => _session.Statistics.Events;
    private IReadOnlyList<long?> _history => _session.Statistics.History;
    private AppTheme _theme;
    private string _target => _session.Target;
    private string _status => _session.Status;
    private bool _paused => _session.Paused;
    private bool _detached;
    private bool ShowResponseTimestamps => LogicalWidth >= 216;
    private bool ShowResponseSheen => !Motion.Disabled && FindForm()?.WindowState != FormWindowState.Maximized;
    private bool _invalidAddress;
    private int _intervalSeconds => _session.IntervalSeconds;
    private float ResponseSheenSeconds => _intervalSeconds * .36f;
    private float ChartScrollSeconds => Math.Min(_intervalSeconds, 2) * .97f;
    private int _timeoutMs => _session.TimeoutMs;
    private int _pauseButtonWidth = 70;

    public event Action<MonitorCard>? RemoveRequested;
    public event Action<MonitorCard>? PopOutRequested;
    public string Address => _target;
    internal string Status => _status;
    internal event Action? StatusChanged;

    // Status presentation: a tinted header band carries the state, the body stays neutral.
    private Color StatusColor => _status switch
    {
        "Online" => _theme.Online,
        "Offline" => _theme.Offline,
        "Waiting" => _theme.Accent,
        _ => _theme.Muted
    };
    private Color HeaderColor => Modern ? BodyColor : _status switch
    {
        "Online" => _theme.OnlineCard,
        "Offline" => _theme.OfflineCard,
        _ => _target.Length == 0 ? _theme.Card : DrawingTools.Mix(_theme.Card, StatusColor, .08f)
    };
    private bool DarkTheme => _theme.Background.GetBrightness() < .45f;
    // The whole card carries its state so the board reads at a glance.
    // Modern cards stay white and only turn a pale rose when the host is down, like the website.
    private Color BodyColor => Modern
        ? (_status == "Offline" && _target.Length != 0 ? DrawingTools.Mix(_theme.Card, _theme.OfflineCard, .85f) : _theme.Card)
        : _target.Length == 0 || _status is not ("Online" or "Offline")
        ? _theme.Card
        : DrawingTools.Mix(_theme.Card, StatusColor, DarkTheme ? .06f : .04f);
    private Color FooterColor => Modern ? BodyColor : DrawingTools.Mix(_theme.Card, _theme.Background, .55f);
    private VisualStyle _style = VisualStyle.Classic;
    // Modern draws an inset rounded card; tiles stay flush so layout is shared with Classic.
    private bool Modern => _style == VisualStyle.Modern && !StatusStrip;
    private const int ModernInset = 8;

    internal void SetVisualStyle(VisualStyle style)
    {
        if (_style == style) return;
        _style = style;
        _fadeStatus = "";
        float? corner = style == VisualStyle.Native ? 4 : null;
        _pingButton.CornerRadius = _pauseButton.CornerRadius = corner;
        PositionChildren();
        _shownBody = _shownHeader = Color.Empty;
        UpdateChildSurfaces();
        Invalidate();
    }

    // Status colours cross-fade instead of snapping when a host goes up or down.
    private string _fadeStatus = "";
    private double _fadeStart = double.NegativeInfinity;
    private Color _fadeFromBody, _fadeFromHeader, _shownBody, _shownHeader;
    private void UpdateStatusFade()
    {
        double now = _animationClock.Elapsed.TotalSeconds;
        if (_status != _fadeStatus)
        {
            _fadeFromBody = _shownBody.IsEmpty ? BodyColor : _shownBody;
            _fadeFromHeader = _shownHeader.IsEmpty ? HeaderColor : _shownHeader;
            _fadeStatus = _status;
            _fadeStart = now;
        }
        float t = Math.Clamp((float)((now - _fadeStart) / .35), 0, 1);
        t = t * t * (3 - 2 * t);
        _shownBody = DrawingTools.Mix(_fadeFromBody, BodyColor, t);
        _shownHeader = DrawingTools.Mix(_fadeFromHeader, HeaderColor, t);
    }
    private bool CompactMonitor => LogicalHeight < 216 || LogicalWidth < 260;
    private int HeaderBottom
    {
        get
        {
            if (_target.Length == 0) return 0;
            if (!CompactMonitor) return LogicalHeight < 260 ? 63 : 74;
            int statusY = StackedFooter ? 58 : LogicalHeight < 145 ? 31 : 40;
            return statusY + 18;
        }
    }
    private static string StatusLabel(string status) => status switch
    {
        "Online" => "ONLINE",
        "Offline" => "OFFLINE",
        "Paused" => "PAUSED",
        "Waiting" => "CHECKING",
        _ => status.ToUpperInvariant()
    };

    public MonitorCard(AppTheme theme) : this(theme, new NativePingTransport(), new WinFormsMonitorScheduler()) { }

    internal MonitorCard(AppTheme theme, IPingTransport transport, IMonitorScheduler scheduler)
    {
        _session = new MonitorSession(transport, scheduler);
        _theme = theme;
        Font = Typography.Interface(9.5f);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);

        _address.BorderStyle = BorderStyle.None;
        _address.Font = _addressFont;
        _address.PlaceholderText = "Enter a hostname or IP address";
        _address.TextChanged += (_, _) =>
        {
            if (_invalidAddress)
            {
                _invalidAddress = false;
                _toolTips.Hide(_address);
            }
            UpdateAddressPresentation();
            PositionChildren();
            InvalidateFooter();
        };
        // The input frame shows keyboard focus with an accent edge, like the tool windows.
        _address.GotFocus += (_, _) => InvalidateFooter();
        _address.LostFocus += (_, _) => InvalidateFooter();
        _address.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; StartOrPing(); } };
        Controls.Add(_address);

        SetupMiniButton(_pingButton, "▶", "Ping");
        _pingButton.Click += (_, _) => StartOrPing();
        Controls.Add(_pingButton);

        SetupMiniButton(_pauseButton, "Ⅱ", "Pause");
        _pauseButton.Click += (_, _) => SetPaused(!_paused);
        Controls.Add(_pauseButton);

        _removeButton.Click += (_, _) => RemoveRequested?.Invoke(this);
        Controls.Add(_removeButton);
        BindFeatureTip(_removeButton, () => "Remove monitor");

        _popButton.Click += (_, _) =>
        {
            if (!_detached)
            {
                PopOutRequested?.Invoke(this);
                return;
            }

            if (FindForm() is not Form popup) return;
            popup.TopMost = !popup.TopMost;
            _popButton.IsActive = popup.TopMost;
            _popButton.AccessibleName = popup.TopMost
                ? "Unpin monitor from the top"
                : "Keep monitor above other windows";
            _popButton.Invalidate();
        };
        Controls.Add(_popButton);
        BindFeatureTip(_popButton, () => _detached
            ? _popButton.IsActive ? "Unpin from always on top" : "Pin above other applications"
            : "Open in a separate window");

        _settingsButton.Click += (_, _) => ShowSettings();
        Controls.Add(_settingsButton);
        BindFeatureTip(_settingsButton, () => "Monitor settings");

        _session.Changed += SessionChanged;
        // The timer marks "animating" and is a slow watchdog; FrameClock drives the actual frames.
        _responseAnimationTimer.Tick += (_, _) => AnimationFrame();
        FrameClock.Track(this);
        SetTheme(theme);
    }

    bool IFrameAnimated.IsAnimating => _responseAnimationTimer.Enabled;

    public void AnimationFrame()
    {
        {
            double duration = ShowResponseSheen ? Math.Max(.72, ResponseSheenSeconds) : .72;
            // Cards with a chart keep animating for the whole interval so the graph glides continuously.
            if (!StatusStrip && (Modern || !CompactMonitor || LogicalHeight >= 380)) duration = Math.Max(duration, ChartScrollSeconds);
            if (Modern) duration = Math.Max(duration, 2 * PacketLegSeconds + .5);
            bool fading = _animationClock.Elapsed.TotalSeconds - _fadeStart < Motion.StatusFadeSeconds;
            if (!fading && _animationClock.Elapsed.TotalSeconds - _lastEventAnimationSeconds >= duration)
                _responseAnimationTimer.Stop();
            // Nobody can see a minimized window or a tile scrolled out of view: skip the frame
            // and let the next sample restart the animation. This keeps idle CPU near zero.
            if (!IsOnScreen)
            {
                _responseAnimationTimer.Stop();
                return;
            }
            // Modern cards repaint only the moving parts (packet row and graph); a whole-card
            // repaint per frame was what made the motion stutter on large, high-DPI cards.
            if (Modern && !fading && !_animBounds.IsEmpty) Invalidate(ToDevice(_animBounds));
            else Invalidate();
            Update();
        }
    }

    // The footer is laid out in 96-DPI units, so its repaint band must scale with the display.
    private void InvalidateFooter()
    {
        int band = Dpi(StackedFooter ? 76 : 64);
        Invalidate(new Rectangle(0, Math.Max(0, Height - band), Width, band));
    }

    private bool IsOnScreen
    {
        get
        {
            if (!Visible || !IsHandleCreated || FindForm() is not Form form ||
                form.WindowState == FormWindowState.Minimized || !form.Visible) return false;
            if (Parent is not { } parent) return true;
            return parent.ClientRectangle.IntersectsWith(Bounds);
        }
    }

    private void SetupMiniButton(PillButton button, string glyph, string text)
    {
        button.Glyph = glyph;
        button.Text = text;
        button.Font = _actionFont;
    }

    private void BindFeatureTip(Control control, Func<string> text)
    {
        control.MouseEnter += (_, _) =>
        {
            _toolTips.Hide(control);
            _toolTips.Show(text(), control,
                new Point(control.Width / 2, control.Height + 5), 5000);
        };
        control.MouseLeave += (_, _) => _toolTips.Hide(control);
        control.MouseDown += (_, _) => _toolTips.Hide(control);
    }

    public void FocusAddress()
    {
        if (StatusStrip) Focus();
        else _address.Focus();
    }

    public void SetDetached(bool detached)
    {
        _detached = detached;
        _popButton.Kind = detached ? CardActionKind.Pin : CardActionKind.PopOut;
        _popButton.IsActive = detached && FindForm()?.TopMost == true;
        _popButton.AccessibleName = detached
            ? "Keep monitor above other windows"
            : "Open monitor in a separate window";
        _popButton.Invalidate();
    }

    public HostDefinition GetDefinition() => new(_target, _intervalSeconds, _timeoutMs, _paused);

    // New, empty monitors take the app-wide defaults from Settings.
    internal void ApplyDefaults(int intervalSeconds, int timeoutMs)
    {
        _session.Configure(intervalSeconds, timeoutMs);
        Invalidate();
    }
    internal HostDefinition GetFavoriteDefinition() =>
        new(ResolveAlias(_address.Text.Trim()), _intervalSeconds, _timeoutMs, _paused);
    internal MonitorHistory History { get; } = new();
    internal Func<string, string> ResolveAlias = static input => input;
    internal event Action<MonitorCard, PingEvent>? SampleAccepted;

    public void LoadDefinition(HostDefinition definition)
    {
        _session.Configure(definition.IntervalSeconds, definition.TimeoutMs);
        _session.Start(definition.Address ?? "", newStatisticsSession: true);
        _address.Text = _session.Target;
        SetPaused(definition.Paused);
    }

    public void SetPaused(bool paused)
    {
        if (paused) _session.Pause();
        else { _session.Resume(); _ = ProbeAsync(); }
    }

    private void ShowSettings()
    {
        using var dialog = new HostSettingsDialog(_theme, _intervalSeconds, _timeoutMs, _paused);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        _session.Configure(dialog.IntervalSeconds, dialog.TimeoutMs);
        SetPaused(dialog.Paused);
    }

    public void ClearMonitor()
    {
        ResetResponseAnimation();
        _session.Clear();
        _address.Clear();
        _address.Focus();
        UpdateChildSurfaces();
        Invalidate();
    }

    public void SetTheme(AppTheme theme)
    {
        _theme = theme;
        BackColor = theme.Background;
        _address.BackColor = theme.Input;
        _address.ForeColor = theme.Foreground;
        _pingButton.FillColor = theme.Accent;
        _pingButton.HoverColor = theme.AccentHover;
        _pingButton.TextColor = Color.White;
        _pauseButton.TextColor = theme.Accent;
        foreach (var button in new[] { _removeButton, _popButton, _settingsButton })
        {
            button.HoverColor = DrawingTools.Mix(theme.Card, theme.Accent, .10f);
            button.IconColor = theme.Muted;
            button.ActiveColor = theme.Accent;
        }
        UpdateChildSurfaces();
        Invalidate();
    }

    private void UpdateChildSurfaces()
    {
        Color footerColor = FooterColor;
        Color headerColor = HeaderColor;
        Color inputColor = _status == "Online"
            ? DrawingTools.Mix(_theme.Input, _theme.Online, .06f)
            : _status == "Offline"
                ? DrawingTools.Mix(_theme.Input, _theme.Offline, .06f)
                : _theme.Input;
        _address.BackColor = inputColor;
        UpdateAddressPresentation();
        _pingButton.BackColor = footerColor;
        _pauseButton.Visible = !string.IsNullOrWhiteSpace(_target);
        _pauseButton.Glyph = _paused ? "▶" : "Ⅱ";
        _pauseButton.Text = _paused ? "Resume" : "Pause";
        _pauseButtonWidth = _pauseButton.Visible ? MeasurePauseButtonWidth() : 70;
        _pauseButton.FillColor = DrawingTools.Mix(footerColor, _theme.Accent, .10f);
        _pauseButton.HoverColor = DrawingTools.Mix(footerColor, _theme.Accent, .18f);
        _pauseButton.TextColor = _theme.Accent;
        _pauseButton.BackColor = footerColor;
        _pauseButton.AccessibleName = _paused ? "Resume monitor" : "Pause monitor";
        _pauseButton.Invalidate();
        foreach (var button in new[] { _removeButton, _popButton, _settingsButton })
        {
            button.BackColor = headerColor;
            button.HoverColor = DrawingTools.Mix(headerColor, _theme.Foreground, .08f);
            button.Invalidate();
        }
        PositionChildren();
    }

    private int MeasurePauseButtonWidth()
    {
        string label = $"{_pauseButton.Glyph}  {_pauseButton.Text}";
        Size measured = TextRenderer.MeasureText(label, _pauseButton.Font,
            new Size(int.MaxValue, 34), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        int padding = CompactFooter ? 12 : 16;
        return Math.Clamp((int)Math.Ceiling(measured.Width * 96d / DeviceDpi) + padding, CompactFooter ? 58 : 70, 108);
    }

    private bool AddressIsAccepted =>
        !string.IsNullOrWhiteSpace(_target) &&
        string.Equals(ResolveAlias(_address.Text.Trim()), _target, StringComparison.OrdinalIgnoreCase);

    private void UpdateAddressPresentation()
    {
        bool accepted = AddressIsAccepted;
        _address.TextAlign = accepted ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _address.ForeColor = accepted
            ? _status == "Online" ? _theme.Online
                : _status == "Offline" ? _theme.Offline
                : _theme.Foreground
            : _theme.Foreground;
        _address.AccessibleDescription = accepted
            ? "Accepted monitoring target. Select or type to edit."
            : "Enter a hostname or IP address, then press Ping.";
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        PositionChildren();
    }

    private void PositionChildren()
    {
        bool strip = StatusStrip;
        _address.Visible = _pingButton.Visible = _settingsButton.Visible = _popButton.Visible = _removeButton.Visible = !strip;
        _pauseButton.Visible = !strip && _target.Length != 0;
        TabStop = strip;
        Cursor = strip ? Cursors.Hand : Cursors.Default;
        AccessibleName = strip ? (_target.Length == 0 ? "Open empty host monitor" : $"Open monitor for {_target}. {_status}") : null;
        if (strip) return;
        bool compact = CompactFooter;
        bool stacked = StackedFooter;
        Font addressFont = compact ? _compactAddressFont : _addressFont;
        Font actionFont = compact ? _compactActionFont : _actionFont;
        if (!ReferenceEquals(_address.Font, addressFont)) _address.Font = addressFont;
        if (!ReferenceEquals(_pingButton.Font, actionFont)) _pingButton.Font = actionFont;
        _pingButton.Glyph = stacked ? "" : "▶";
        _pauseButton.Glyph = stacked ? "" : _paused ? "▶" : "Ⅱ";
        if (!ReferenceEquals(_pauseButton.Font, actionFont))
        {
            _pauseButton.Font = actionFont;
            if (_pauseButton.Visible) _pauseButtonWidth = MeasurePauseButtonWidth();
        }
        var footer = FooterBounds();
        SetLogicalBounds(_pingButton, footer.Ping.X, footer.Ping.Y, footer.Ping.Width, footer.Ping.Height);
        SetLogicalBounds(_pauseButton, footer.Pause.X, footer.Pause.Y, footer.Pause.Width, footer.Pause.Height);
        int inset = AddressIsAccepted && footer.Address.Width >= 120 ? 30 : compact ? 5 : 7;
        int textWidth = Math.Max(1, footer.Address.Width - 2 * inset);
        string hint = textWidth >= 215 && !compact ? "Enter a hostname or IP address"
            : textWidth >= 116 ? "Hostname or IP address" : "Host or IP";
        if (_address.PlaceholderText != hint) _address.PlaceholderText = hint;
        int inputHeight = _address.PreferredHeight;
        _address.SetBounds(Dpi(footer.Address.Left + inset), Dpi(footer.Address.Top + footer.Address.Height / 2) - inputHeight / 2,
            Dpi(textWidth), inputHeight);
        int iconSize = stacked ? 20 : 26;
        int iconGap = stacked ? 2 : 4;
        int iconRight = LogicalWidth - (stacked ? 8 : 18) - (Modern ? (stacked ? 6 : 2) : 0);
        int iconTop = Modern ? ModernInset + 9 : 9;
        SetLogicalBounds(_removeButton, iconRight - iconSize, iconTop, iconSize, iconSize);
        SetLogicalBounds(_popButton, iconRight - 2 * iconSize - iconGap, iconTop, iconSize, iconSize);
        SetLogicalBounds(_settingsButton, iconRight - 3 * iconSize - 2 * iconGap, iconTop, iconSize, iconSize);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (StatusStrip && e.Button == MouseButtons.Left) PopOutRequested?.Invoke(this);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (StatusStrip && e.KeyCode is Keys.Enter or Keys.Space)
        {
            e.SuppressKeyPress = true;
            PopOutRequested?.Invoke(this);
        }
    }

    private (Rectangle Address, Rectangle Ping, Rectangle Pause) FooterBounds()
    {
        if (StackedFooter)
        {
            int inset = Modern ? 13 : 6;
            const int gapBetweenButtons = 4;
            int available = Math.Max(1, LogicalWidth - 2 * inset);
            int actionsTop = LogicalHeight - 30 - (Modern ? 8 : 0);
            int actionWidth = Math.Min(70, _pauseButton.Visible ? Math.Max(1, (available - gapBetweenButtons) / 2) : available);
            int groupWidth = _pauseButton.Visible ? 2 * actionWidth + gapBetweenButtons : actionWidth;
            int groupLeft = (LogicalWidth - groupWidth) / 2;
            int stackedPingLeft = groupLeft + (_pauseButton.Visible ? actionWidth + gapBetweenButtons : 0);
            return (new Rectangle(inset, actionsTop - 34, available, 28),
                new Rectangle(stackedPingLeft, actionsTop, actionWidth, 24),
                new Rectangle(groupLeft, actionsTop, actionWidth, 24));
        }
        bool compact = CompactFooter;
        int edge = Modern ? (compact ? 18 : 22) : compact ? 12 : 18;
        int gap = compact ? 6 : 10;
        int buttonWidth = compact ? 58 : 68;
        int buttonHeight = compact ? 24 : 28;
        int fieldHeight = compact ? 30 : 36;
        int centerY = LogicalHeight - (compact ? 23 : 30) - (Modern ? (compact ? 7 : 8) : 0);
        int pingLeft = LogicalWidth - edge - buttonWidth;
        int pauseWidth = Math.Clamp(_pauseButtonWidth, 1, Math.Max(1, pingLeft - edge - 92));
        var ping = new Rectangle(pingLeft, centerY - buttonHeight / 2, buttonWidth, buttonHeight);
        var pause = new Rectangle(pingLeft - gap - pauseWidth, centerY - buttonHeight / 2, pauseWidth, buttonHeight);
        int addressRight = (_pauseButton.Visible ? pause.Left : ping.Left) - gap;
        return (new Rectangle(edge, centerY - fieldHeight / 2, Math.Max(1, addressRight - edge), fieldHeight), ping, pause);
    }

    private void SetLogicalBounds(Control control, int x, int y, int width, int height)
        => control.SetBounds(Dpi(x), Dpi(y), Dpi(width), Dpi(height));

    internal bool IsMonitoring => _target.Length != 0 && !_paused;

    internal void StartConfiguredMonitor()
    {
        if (AddressIsAccepted && _paused)
        {
            SetPaused(false);
            return;
        }

        if (MonitorLibrary.IsHost(ResolveAlias(_address.Text.Trim())))
            StartOrPing();
    }

    private void StartOrPing()
    {
        string input = _address.Text.Trim();
        if (input.Length == 0) { _address.Focus(); return; }
        string address = ResolveAlias(input);
        if (!MonitorLibrary.IsHost(address))
        {
            // Inline feedback: the field turns red and explains itself, no modal interruption.
            _invalidAddress = true;
            _address.Focus();
            _address.SelectAll();
            InvalidateFooter();
            _address.AccessibleDescription = "Not a valid hostname, IP address, or saved alias.";
            if (IsHandleCreated && _address.IsHandleCreated)
                _toolTips.Show("Enter a valid hostname, IP address, or saved alias.", _address,
                    new Point(0, -_address.Height - Dpi(14)), 3500);
            return;
        }
        if (!string.Equals(_address.Text, input, StringComparison.Ordinal))
            _address.Text = input;
        if (!string.Equals(address, _target, StringComparison.OrdinalIgnoreCase))
            ResetResponseAnimation();
        _session.Start(address);
        _ = ProbeAsync();
    }

    private Task ProbeAsync() => _session.ProbeAsync();

    private void SessionChanged(bool acceptedResponse)
    {
        if (IsDisposed || Disposing) return;
        if (acceptedResponse)
        {
            _lastEventAnimationSeconds = _animationClock.Elapsed.TotalSeconds;
            _responseAnimationTimer.Start(); FrameClock.Wake();
            SampleAccepted?.Invoke(this, _events[^1]);
        }
        if (_status != _fadeStatus && !_shownBody.IsEmpty)
        {
            UpdateStatusFade();
            _responseAnimationTimer.Start(); FrameClock.Wake();
        }
        if (_status != _sinceStatus)
        {
            _sinceStatus = _status;
            _statusSince = _status is "Online" or "Offline" ? DateTime.Now : null;
        }
        if (!acceptedResponse && (_paused || _target.Length == 0))
            History.Reset(_target);
        UpdateChildSurfaces();
        Invalidate();
        StatusChanged?.Invoke();
    }

    private void ResetResponseAnimation()
    {
        _responseAnimationTimer.Stop();
        _lastEventAnimationSeconds = double.NegativeInfinity;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        bool online = _status == "Online";
        bool offline = _status == "Offline";
        UpdateStatusFade();
        Rectangle input = StatusStrip ? Rectangle.Empty : FooterBounds().Address;
        int dividerY = input.Top - 7;
        if (Modern)
        {
            // The soft-shadowed card shell is the costliest part of a frame; it is drawn once into a
            // cached bitmap and only copied (clipped) on animation frames.
            var saved = g.CompositingMode;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(ModernBackdrop(dividerY), e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
            g.CompositingMode = saved;
        }
        else
            using (var surface = new SolidBrush(StatusStrip ? _shownHeader : _shownBody))
                g.FillRectangle(surface, e.ClipRectangle);
        g.ScaleTransform(DeviceDpi / 96f, DeviceDpi / 96f);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        if (StatusStrip)
        {
            DrawStatusStrip(g, online ? _theme.Online : offline ? _theme.Offline : _theme.Muted);
            return;
        }
        if (!Modern)
        {
            DrawHeaderBand(g);
            using (var footer = new SolidBrush(FooterColor))
                g.FillRectangle(footer, 0, dividerY, LogicalWidth, LogicalHeight - dividerY + 1);
            using (var divider = new Pen(_theme.Separator))
                g.DrawLine(divider, 0, dividerY, LogicalWidth, dividerY);
        }
        Color inputColor = online
            ? DrawingTools.Mix(_theme.Input, _theme.Online, .06f)
            : offline
                ? DrawingTools.Mix(_theme.Input, _theme.Offline, .06f)
                : _theme.Input;
        using (var inputPath = DrawingTools.Rounded(input, Math.Min(8, input.Height / 2f)))
        using (var inputFill = new SolidBrush(inputColor))
        {
            g.FillPath(inputFill, inputPath);
            Color edgeColor = online || offline || AddressIsAccepted
                ? DrawingTools.Mix(_theme.Border, online ? _theme.Online : offline ? _theme.Offline : _theme.Accent, .55f)
                : _theme.Border;
            float edgeWidth = 1f;
            if (_invalidAddress) { edgeColor = _theme.Offline; edgeWidth = 1.5f; }
            // While a host is running the edge keeps its status colour unless keyboard focus cues are on.
            else if (_address.Focused && (!AddressIsAccepted || ShowFocusCues)) { edgeColor = _theme.Accent; edgeWidth = 1.5f; }
            using var inputBorder = new Pen(edgeColor, edgeWidth);
            g.DrawPath(inputBorder, inputPath);
        }

        if (AddressIsAccepted && input.Width >= 120)
        {
            Color acceptedColor = online ? _theme.Online : offline ? _theme.Offline : _theme.Accent;
            float iconX = input.Left + 16;
            float iconY = input.Top + input.Height / 2f;
            using var badgeFill = new SolidBrush(Color.FromArgb(22, acceptedColor));
            using var badgeBorder = new Pen(Color.FromArgb(150, acceptedColor), 1f);
            using var check = new Pen(acceptedColor, 1.65f)
            { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            g.FillEllipse(badgeFill, iconX - 8, iconY - 8, 16, 16);
            g.DrawEllipse(badgeBorder, iconX - 8, iconY - 8, 16, 16);
            g.DrawLines(check,
            [
                new PointF(iconX - 4, iconY),
                new PointF(iconX - 1, iconY + 3),
                new PointF(iconX + 5, iconY - 4)
            ]);
        }

        if (string.IsNullOrWhiteSpace(_target))
        {
            DrawEmptyState(g, dividerY);
            return;
        }
        if (Modern) DrawModernMonitor(g, dividerY);
        else if (CompactMonitor) DrawCompactMonitor(g);
        else DrawMonitor(g);
    }

    // ---- Modern style: the NetPing website card ----------------------------------------

    private RectangleF ModernCard => new(ModernInset, ModernInset,
        Math.Max(1, LogicalWidth - 2 * ModernInset), Math.Max(1, LogicalHeight - 2 * ModernInset));

    private Bitmap? _backdrop;
    private (Size Size, int Dpi, Color Body, AppTheme Theme, string Status, int Divider) _backdropKey;
    private Bitmap ModernBackdrop(int dividerY)
    {
        var key = (Size, DeviceDpi, _shownBody, _theme, _status, dividerY);
        if (_backdrop is not null && _backdropKey == key) return _backdrop;
        _backdrop?.Dispose();
        _backdrop = new Bitmap(Math.Max(1, Width), Math.Max(1, Height), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        _backdropKey = key;
        using var g = Graphics.FromImage(_backdrop);
        g.Clear(_theme.Background);
        g.ScaleTransform(DeviceDpi / 96f, DeviceDpi / 96f);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        DrawModernCardShell(g);
        using var divider = new Pen(DrawingTools.Mix(_shownBody, _theme.Border, .8f));
        g.DrawLine(divider, ModernInset + 14, dividerY, LogicalWidth - ModernInset - 14, dividerY);
        return _backdrop;
    }

    private void DrawModernCardShell(Graphics g)
    {
        var card = ModernCard;
        bool down = _status == "Offline" && _target.Length != 0;
        // A soft, cheap shadow: three widening translucent outlines below the card.
        Color shadow = DarkTheme ? Color.Black : _theme.Foreground;
        for (int layer = 3; layer >= 1; layer--)
        {
            using var shade = DrawingTools.Rounded(new RectangleF(card.X - layer * .5f, card.Y + layer, card.Width + layer, card.Height + layer * .5f), 14 + layer);
            using var brush = new SolidBrush(Color.FromArgb(DarkTheme ? 26 + 10 * (3 - layer) : 4 + 3 * (3 - layer), shadow));
            g.FillPath(brush, shade);
        }
        using var shell = DrawingTools.Rounded(card, 14);
        using (var fill = new SolidBrush(_shownBody)) g.FillPath(fill, shell);
        Color edge = down ? DrawingTools.Mix(_theme.Border, _theme.Offline, DarkTheme ? .45f : .38f) : _theme.Border;
        using var border = new Pen(edge, 1f);
        g.DrawPath(border, shell);
    }

    private static string ModernStatusText(string status) => status switch
    {
        "Online" => "Online",
        "Offline" => "Offline",
        "Paused" => "Paused",
        "Waiting" => "Checking",
        _ => status
    };

    private Color LatencyTone(PingEvent sample) => !sample.Success ? _theme.Offline
        : sample.Latency >= 250 ? _theme.Offline
        : sample.Latency >= 100 ? (DarkTheme ? Color.FromArgb(251, 191, 36) : Color.FromArgb(217, 119, 6))
        : _theme.Online;

    private void DrawModernMonitor(Graphics g, int dividerY)
    {
        EnsureResolved();
        var card = ModernCard;
        var typographic = StringFormat.GenericTypographic;
        bool narrow = card.Width < 210;
        // Below ~340 px the pill moves under the address so the address is never truncated.
        bool stackHeader = card.Width < 340;
        float x = card.Left + (narrow ? 10 : 14), right = card.Right - (narrow ? 10 : 14);
        float headerY = card.Top + (stackHeader ? 38 : 12);
        int iconsLeft = (int)Math.Round(_settingsButton.Left * 96d / DeviceDpi);
        _chartFrame = RectangleF.Empty;
        _animBounds = RectangleF.Empty;

        // Header: monospace address on the left, status pill to the left of the card actions.
        using var pillFont = PaintInterface(7.5f, FontStyle.Bold);
        string pillText = ModernStatusText(_status);
        SizeF pillSize = g.MeasureString(pillText, pillFont, PointF.Empty, typographic);
        float pillWidth = pillSize.Width + 18, pillHeight = 19;
        float pillRight = stackHeader ? x + pillWidth : iconsLeft - 6;
        float pillX = pillRight - pillWidth, pillY = headerY + 1;
        Color status = StatusColor;
        using (var pill = DrawingTools.Rounded(new RectangleF(pillX, pillY, pillWidth, pillHeight), pillHeight / 2))
        using (var pillFill = new SolidBrush(Color.FromArgb(DarkTheme ? 46 : 28, status)))
            g.FillPath(pillFill, pill);
        using (var pillBrush = new SolidBrush(DarkTheme ? DrawingTools.Mix(status, Color.White, .15f) : DrawingTools.Mix(status, Color.Black, .08f)))
            g.DrawString(pillText, pillFont, pillBrush, pillX + 9, pillY + (pillHeight - pillSize.Height) / 2 - .5f, typographic);

        using var hostFont = new Font(Typography.MonoFamily, (narrow ? 9.5f : 10.5f) * 96f / 72f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var ink = new SolidBrush(_theme.Foreground);
        using var muted = new SolidBrush(_theme.Muted);
        using var noWrap = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        float hostWidth = Math.Max(1, (stackHeader ? right : pillX - 8) - x);
        float hostY = stackHeader ? card.Top + 12 : headerY;
        if (stackHeader) hostWidth = Math.Max(1, iconsLeft - 6 - x);
        g.DrawString(_target, hostFont, ink, new RectangleF(x, hostY, hostWidth, 22), noWrap);

        // Subline: resolved address and how long the host has held its current status.
        float contentTop = headerY + 28;
        string subline = ModernSubline();
        if (!narrow && subline.Length > 0 && dividerY - contentTop >= 150)
        {
            using var subFont = PaintInterface(7.5f);
            float subX = stackHeader ? pillRight + 8 : x;
            float subY = stackHeader ? pillY + 3 : headerY + 23;
            g.DrawString(subline, subFont, muted, new RectangleF(subX, subY, Math.Max(1, right - subX), 14), noWrap);
            if (!stackHeader) contentTop += 12;
        }

        // Stats row sits just above the input divider: big latency and quality on the left, loss on the right.
        float statsBottom = dividerY - 8;
        bool showStats = statsBottom - contentTop >= 34;
        float statsTop = showStats ? statsBottom - 30 : statsBottom;
        PingEvent? latest = _events.Count > 0 ? _events[^1] : null;
        if (showStats)
        {
            using var bigFont = PaintRoyal(narrow ? 16f : 19f, FontStyle.Bold);
            using var unitFont = PaintInterface(narrow ? 8f : 9f);
            using var lossFont = PaintRoyal(narrow ? 10.5f : 12f, FontStyle.Bold);
            string big = latest is { Success: true } ok ? ok.Latency.ToString() : "—";
            SizeF bigSize = g.MeasureString(big, bigFont, PointF.Empty, typographic);
            using var bigBrush = new SolidBrush(latest is { Success: false } ? _theme.Offline : _theme.Foreground);
            g.DrawString(big, bigFont, bigBrush, x - 1, statsBottom - bigSize.Height, typographic);
            SizeF unitSize = g.MeasureString("ms", unitFont, PointF.Empty, typographic);
            g.DrawString("ms", unitFont, muted, x + bigSize.Width + 3, statsBottom - unitSize.Height - 3, typographic);

            string loss = $"{_session.Statistics.LossPercent:0}";
            string lossUnit = narrow ? "%" : "% loss";
            SizeF lossUnitSize = g.MeasureString(lossUnit, unitFont, PointF.Empty, typographic);
            SizeF lossSize = g.MeasureString(loss, lossFont, PointF.Empty, typographic);
            float lossLeft = right - lossUnitSize.Width - 3 - lossSize.Width;
            g.DrawString(lossUnit, unitFont, muted, right - lossUnitSize.Width, statsBottom - lossUnitSize.Height - 3, typographic);
            using var lossBrush = new SolidBrush(_session.Statistics.LossPercent > 0 ? _theme.Offline : _theme.Foreground);
            g.DrawString(loss, lossFont, lossBrush, lossLeft, statsBottom - lossSize.Height - 1, typographic);

            // A quiet quality grade next to the latency: tinted text on a faint chip.
            if (!narrow && !_paused && QualityGrade() is { } grade)
            {
                using var gradeFont = PaintInterface(7.5f, FontStyle.Bold);
                var (gradeText, gradeTone) = grade;
                SizeF gradeSize = g.MeasureString(gradeText, gradeFont, PointF.Empty, typographic);
                float chipX = x + bigSize.Width + 3 + unitSize.Width + 10, chipH = 18, chipW = gradeSize.Width + 16;
                if (chipX + chipW < lossLeft - 10)
                {
                    float chipY = statsBottom - chipH - 2;
                    using (var chip = DrawingTools.Rounded(new RectangleF(chipX, chipY, chipW, chipH), chipH / 2))
                    using (var chipFill = new SolidBrush(Color.FromArgb(DarkTheme ? 40 : 24, gradeTone)))
                        g.FillPath(chipFill, chip);
                    using var gradeBrush = new SolidBrush(DarkTheme ? DrawingTools.Mix(gradeTone, Color.White, .15f) : DrawingTools.Mix(gradeTone, Color.Black, .1f));
                    g.DrawString(gradeText, gradeFont, gradeBrush, chipX + 8, chipY + (chipH - gradeSize.Height) / 2 - .5f, typographic);
                }
            }
        }

        // Metrics strip above the stats when the card is tall enough: min / avg / max / jitter / received.
        const float metricsHeight = 42;
        bool showMetrics = showStats && card.Width >= 230 && statsTop - contentTop >= 28 + 80 + metricsHeight && _history.Count > 0;
        float metricsTop = showMetrics ? statsTop - metricsHeight : statsTop;
        if (showMetrics) DrawModernMetrics(g, x, right, metricsTop + 2);

        // Path row: You ···· ● host, with a packet travelling out and back on each reply.
        float pathY = contentTop + 12;
        bool showPath = metricsTop - contentTop >= 28;
        if (showPath)
        {
            using var smallFont = PaintInterface(7.5f, FontStyle.Bold);
            using var timeFont = new Font(Typography.MonoFamily, 8.5f * 96f / 72f, FontStyle.Bold, GraphicsUnit.Pixel);
            string time = latest is null ? "—" : latest.Success ? $"{ShownLatency(latest):0} ms" : "timeout";
            SizeF timeSize = g.MeasureString(time, timeFont, PointF.Empty, typographic);
            using (var timeBrush = new SolidBrush(latest is null ? _theme.Muted : LatencyTone(latest)))
                g.DrawString(time, timeFont, timeBrush, right - timeSize.Width, pathY - timeSize.Height / 2, typographic);
            float trackLeft = x;
            if (!narrow)
            {
                SizeF you = g.MeasureString("You", smallFont, PointF.Empty, typographic);
                g.DrawString("You", smallFont, muted, x, pathY - you.Height / 2 - .5f, typographic);
                trackLeft = x + you.Width + 8;
            }
            // The "You" end is a plain small node.
            using (var youNode = new SolidBrush(Color.FromArgb(DarkTheme ? 150 : 120, _theme.Muted)))
                g.FillEllipse(youNode, trackLeft + .5f, pathY - 2.5f, 5, 5);
            trackLeft += 11;
            float hostX = right - timeSize.Width - 14;
            float trackRight = hostX - 9;
            if (trackRight - trackLeft > 12)
            {
                using var track = new Pen(Color.FromArgb(DarkTheme ? 70 : 48, _theme.Foreground), 1.6f) { DashPattern = [2f, 2.5f] };
                g.DrawLine(track, trackLeft, pathY, trackRight, pathY);
            }
            Color hostColor = _paused ? _theme.Muted : status;
            using (var ring = new SolidBrush(Color.FromArgb(DarkTheme ? 60 : 40, hostColor)))
                g.FillEllipse(ring, hostX - 7.5f, pathY - 7.5f, 15, 15);
            using (var hostDot = new SolidBrush(hostColor))
                g.FillEllipse(hostDot, hostX - 4.5f, pathY - 4.5f, 9, 9);
            if (!Motion.Disabled && latest is not null && trackRight - trackLeft > 12)
                DrawModernPacket(g, trackLeft, trackRight, hostX, pathY, latest.Success);
            _animBounds = new RectangleF(x - 4, pathY - 16, right - x + 8, 32);
        }

        // The sparkline takes the remaining height (capped so huge cards stay calm), centred.
        float sparkTop = showPath ? pathY + 16 : contentTop;
        float sparkBottom = metricsTop - 8;
        float room = sparkBottom - sparkTop;
        if (room >= 26)
        {
            float sparkHeight = room;
            float sparkY = sparkTop + (room - sparkHeight) / 2;
            var frame = new RectangleF(x - 2, sparkY, right - x + 4, sparkHeight);
            DrawChart(g, frame, modern: true);
            _chartFrame = frame;
            var chartBand = RectangleF.Inflate(frame, 6, 34);
            _animBounds = _animBounds.IsEmpty ? chartBand : RectangleF.Union(_animBounds, chartBand);
        }
    }

    // The path-row latency counts smoothly from the previous reply to the new one.
    private double ShownLatency(PingEvent latest)
    {
        if (Motion.Disabled || _events.Count < 2 || _events[^2] is not { Success: true } previous) return latest.Latency;
        double t = Motion.EaseOutCubic((float)((_animationClock.Elapsed.TotalSeconds - _lastEventAnimationSeconds) / .35));
        return previous.Latency + (latest.Latency - previous.Latency) * t;
    }

    private void DrawModernMetrics(Graphics g, float x, float right, float top)
    {
        var values = _history.Where(value => value.HasValue).Select(value => value!.Value).ToArray();
        string Ms(double? value) => value is double v ? $"{v:0}" : "—";
        long received = _session.Statistics.Attempts - _session.Statistics.Failures;
        var columns = new List<(string Label, string Value, string Unit)>
        {
            ("MIN", Ms(values.Length > 0 ? values.Min() : null), "ms"),
            ("AVG", Ms(values.Length > 0 ? values.Average() : null), "ms"),
            ("MAX", Ms(values.Length > 0 ? values.Max() : null), "ms"),
            ("JITTER", Ms(values.Length > 1 ? Jitter(values) : null), "ms"),
            ("RECEIVED", $"{received}/{_session.Statistics.Attempts}", "")
        };
        float width = right - x;
        int count = width >= 380 ? 5 : width >= 290 ? 4 : 3;
        using var rule = new Pen(DrawingTools.Mix(_shownBody, _theme.Border, .7f));
        g.DrawLine(rule, x, top, right, top);
        using var labelFont = PaintInterface(6.5f, FontStyle.Bold);
        using var valueFont = new Font(Typography.MonoFamily, 9f * 96f / 72f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var unitFont = PaintInterface(7f);
        using var labelBrush = new SolidBrush(_theme.Muted);
        using var valueBrush = new SolidBrush(_theme.Foreground);
        var typographic = StringFormat.GenericTypographic;
        float column = width / count;
        for (int i = 0; i < count; i++)
        {
            var (label, value, unit) = columns[i];
            float cx = x + i * column;
            g.DrawString(label, labelFont, labelBrush, cx, top + 8, typographic);
            g.DrawString(value, valueFont, valueBrush, cx, top + 20, typographic);
            if (unit.Length > 0 && value != "—")
            {
                float vw = g.MeasureString(value, valueFont, PointF.Empty, typographic).Width;
                g.DrawString(unit, unitFont, labelBrush, cx + vw + 2, top + 23, typographic);
            }
        }
    }

    private static double Jitter(IReadOnlyList<long> values)
    {
        if (values.Count < 2) return 0;
        double sum = 0;
        for (int i = 1; i < values.Count; i++) sum += Math.Abs(values[i] - values[i - 1]);
        return sum / (values.Count - 1);
    }

    // Excellent / Good / Fair / Poor from recent average, jitter and loss; null before any reply.
    private (string Text, Color Tone)? QualityGrade()
    {
        if (_history.Count == 0) return null;
        var values = _history.Where(value => value.HasValue).Select(value => value!.Value).ToArray();
        if (values.Length == 0) return null;
        double loss = (_history.Count - values.Length) * 100.0 / _history.Count;
        double average = values.Average(), jitter = Jitter(values);
        Color amber = DarkTheme ? Color.FromArgb(251, 191, 36) : Color.FromArgb(217, 119, 6);
        if (loss >= 5 || average >= 150) return ("Poor", _theme.Offline);
        if (loss > 0 || average >= 80 || jitter >= 30) return ("Fair", amber);
        if (average >= 30 || jitter >= 10) return ("Good", SparkBlue);
        return ("Excellent", _theme.Online);
    }

    private string ModernSubline()
    {
        var parts = new List<string>(2);
        if (_resolvedAddress.Length > 0 && !string.Equals(_resolvedAddress, _target, StringComparison.OrdinalIgnoreCase))
            parts.Add(_resolvedAddress);
        if (_statusSince is DateTime since && !_paused && _status is "Online" or "Offline")
            parts.Add($"{(_status == "Online" ? "Up" : "Down")} for {FormatSpan(DateTime.Now - since)} · since {since:HH:mm}");
        return string.Join("  ·  ", parts);
    }

    private static string FormatSpan(TimeSpan span) => span.TotalSeconds < 60 ? $"{Math.Max(0, (int)span.TotalSeconds)}s"
        : span.TotalMinutes < 60 ? $"{(int)span.TotalMinutes}m {span.Seconds:00}s"
        : span.TotalHours < 24 ? $"{(int)span.TotalHours}h {span.Minutes:00}m"
        : $"{(int)span.TotalDays}d {span.Hours}h";

    // Host names show the address they resolve to. Looked up once per target, only when a
    // UI synchronization context can bring the answer back to this thread.
    private string _resolvedFor = "", _resolvedAddress = "";
    private async void EnsureResolved()
    {
        string target = _target;
        if (target == _resolvedFor) return;
        _resolvedFor = target;
        _resolvedAddress = "";
        if (target.Length == 0 || System.Net.IPAddress.TryParse(target, out _) || SynchronizationContext.Current is null) return;
        try
        {
            var addresses = await System.Net.Dns.GetHostAddressesAsync(target);
            if (IsDisposed || _target != target) return;
            var pick = addresses.FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) ?? addresses.FirstOrDefault();
            _resolvedAddress = pick?.ToString() ?? "";
            Invalidate();
        }
        // A failed lookup only means no subline address; the ping reports reachability itself.
        catch (Exception error) when (error is System.Net.Sockets.SocketException or ArgumentException or InvalidOperationException) { }
    }

    // Chart hover (Modern): nearest sample's time and latency.
    private RectangleF _chartFrame, _animBounds;
    private float? _chartHoverX;
    private DateTime? _statusSince;
    private string _sinceStatus = "";

    private Rectangle ToDevice(RectangleF logical)
    {
        float scale = DeviceDpi / 96f;
        var device = Rectangle.Ceiling(new RectangleF(logical.X * scale, logical.Y * scale, logical.Width * scale, logical.Height * scale));
        device.Inflate(2, 2);
        return device;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!Modern || _chartFrame.IsEmpty) return;
        float lx = e.X * 96f / DeviceDpi, ly = e.Y * 96f / DeviceDpi;
        float? hover = _chartFrame.Contains(lx, ly) ? lx : null;
        if (hover == _chartHoverX) return;
        _chartHoverX = hover;
        Invalidate(ToDevice(RectangleF.Inflate(_chartFrame, 6, 34)));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_chartHoverX is null) return;
        _chartHoverX = null;
        if (!_chartFrame.IsEmpty) Invalidate(ToDevice(RectangleF.Inflate(_chartFrame, 6, 34)));
    }

    // One ping = one full trip: the packet always crosses the whole path and comes back over a
    // fixed, eased duration. The latency itself is shown by the number, not by travel distance.
    internal const double PacketLegSeconds = .45;

    private void DrawModernPacket(Graphics g, float trackLeft, float trackRight, float hostX, float y, bool success)
    {
        double age = _animationClock.Elapsed.TotalSeconds - _lastEventAnimationSeconds;
        const double leg = PacketLegSeconds;
        if (age < 0 || age >= 2 * leg + .5) return;
        float span = trackRight - trackLeft;
        // Position (and alpha) of the packet at a given age; lost packets fade out mid-path.
        (float X, float Alpha, bool Out)? At(double a)
        {
            if (a < 0) return null;
            if (a < leg) return (trackLeft + span * Motion.SmoothStep((float)(a / leg)), Motion.SmoothStep((float)(a / leg) / .15f), true);
            if (!success)
            {
                return null;
            }
            if (a >= 2 * leg) return null;
            float t = Motion.SmoothStep((float)((a - leg) / leg));
            // Home stretch: the dot fades before it reaches the "You" node, so the two never pile up.
            return (trackRight - span * t, 1 - Motion.SmoothStep(Math.Clamp((t - .62f) / .3f, 0, 1)), false);
        }
        Color outColor = SparkBlue, backColor = success ? SparkTeal : _theme.Offline;

        // Host pulse: a soft ring that expands from the host as the reply lands.
        double landed = age - leg;
        if (landed >= 0 && landed < .5)
        {
            float t = Motion.EaseOutCubic((float)(landed / .5));
            float r = 5 + 11 * t;
            Color pulseColor = success ? _theme.Online : _theme.Offline;
            using var pulse = new Pen(Color.FromArgb((int)((DarkTheme ? 150 : 120) * (1 - t)), pulseColor), 1.6f);
            g.DrawEllipse(pulse, hostX - r, y - r, r * 2, r * 2);
        }

        if (!success && age >= leg && age < 2 * leg)
        {
            // Lost: the request reaches the host side and dissolves in soft red.
            float t = (float)((age - leg) / leg);
            float fx = trackRight - span * .12f * Motion.EaseOutCubic(t);
            float fadeOut = 1 - Motion.SmoothStep(t);
            float r = 3.4f + 3f * t;
            using var halo = new SolidBrush(Color.FromArgb((int)(60 * fadeOut), _theme.Offline));
            g.FillEllipse(halo, fx - r * 2.2f, y - r * 2.2f, r * 4.4f, r * 4.4f);
            using var lostDot = new SolidBrush(Color.FromArgb((int)(220 * fadeOut), _theme.Offline));
            g.FillEllipse(lostDot, fx - r, y - r, r * 2, r * 2);
            return;
        }
        if (At(age) is not { } now) return;
        var (px, alpha, outbound) = now;
        Color color = outbound ? outColor : backColor;

        // One clean dot with a soft glow that hugs it: a radial falloff a few px beyond the dot.
        const float core = 3.4f, reach = 7.5f;
        using (var glowPath = new GraphicsPath())
        {
            glowPath.AddEllipse(px - reach, y - reach, reach * 2, reach * 2);
            using var glow = new PathGradientBrush(glowPath)
            {
                CenterPoint = new PointF(px, y),
                CenterColor = Color.FromArgb((int)((DarkTheme ? 120 : 95) * alpha), color),
                SurroundColors = [Color.FromArgb(0, color)]
            };
            g.FillPath(glow, glowPath);
        }
        using (var dot = new SolidBrush(Color.FromArgb((int)(255 * alpha), color)))
            g.FillEllipse(dot, px - core, y - core, core * 2, core * 2);
    }

    private void DrawHeaderBand(Graphics g)
    {
        int bottom = HeaderBottom;
        if (bottom <= 0) return;
        Color status = StatusColor;
        using (var band = new SolidBrush(_shownHeader))
            g.FillRectangle(band, 0, 0, LogicalWidth, bottom);
        using (var edge = new Pen(DrawingTools.Mix(_shownHeader, status, .16f)))
            g.DrawLine(edge, 0, bottom, LogicalWidth, bottom);
        using var accent = new SolidBrush(status);
        g.FillRectangle(accent, 0, 0, LogicalWidth, 2);
    }

    private void DrawEmptyState(Graphics g, int dividerY)
    {
        // A quiet, text-only hint: no illustration, muted colours, interface type.
        int top = 40, bottom = dividerY - 6;
        if (bottom - top < 48 || LogicalWidth < 160) return;
        using var title = PaintInterface(9.5f, FontStyle.Bold);
        using var detail = PaintInterface(8.5f);
        using var titleBrush = new SolidBrush(DrawingTools.Mix(_theme.Muted, _theme.Foreground, .35f));
        using var muted = new SolidBrush(_theme.Muted);
        using var center = new StringFormat
        {
            Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter
        };
        float textTop = top + (bottom - top) / 2f - 20;
        g.DrawString("No host", title, titleBrush,
            new RectangleF(12, textTop, LogicalWidth - 24, 20), center);
        g.DrawString("Enter a hostname or IP address below.", detail, muted,
            new RectangleF(16, textTop + 20, LogicalWidth - 32, Math.Max(1, bottom - textTop - 20)), center);
    }

    // Returns the pill width; the dot pulses briefly when a response arrives.
    private float DrawStatusPill(Graphics g, float x, float y, bool rightAligned, float pulse, bool small)
    {
        Color color = StatusColor;
        string text = StatusLabel(_status);
        using var font = PaintInterface(small ? 7.5f : 8f, FontStyle.Bold);
        SizeF size = g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic);
        float height = small ? 18 : 20, dot = small ? 6 : 7, padding = small ? 7 : 9;
        float width = padding + dot + 6 + size.Width + padding;
        if (rightAligned) x -= width;
        var pill = new RectangleF(x, y, width, height);
        using (var path = DrawingTools.Rounded(pill, height / 2f))
        using (var fill = new SolidBrush(Color.FromArgb(_theme.Background.GetBrightness() < .45f ? 44 : 30, color)))
        using (var rim = new Pen(Color.FromArgb(70, color)))
        {
            g.FillPath(fill, path);
            g.DrawPath(rim, path);
        }
        float dotX = x + padding, dotY = y + (height - dot) / 2f;
        if (pulse > 0)
        {
            using var glow = new SolidBrush(Color.FromArgb((int)(pulse * 70), color));
            float grow = pulse * 4;
            g.FillEllipse(glow, dotX - grow, dotY - grow, dot + 2 * grow, dot + 2 * grow);
        }
        using (var mark = new SolidBrush(color))
            g.FillEllipse(mark, dotX, dotY, dot, dot);
        using var label = new SolidBrush(DrawingTools.Mix(color, _theme.Foreground, .18f));
        g.DrawString(text, font, label, dotX + dot + 6, y + (height - size.Height) / 2f - .5f, StringFormat.GenericTypographic);
        return width;
    }

    private void DrawStatusStrip(Graphics g, Color status)
    {
        using var mark = new SolidBrush(status);
        float dot = Math.Min(8, Math.Max(1, LogicalWidth - 2));
        g.FillEllipse(mark, (LogicalWidth - dot) / 2f, 10, dot, dot);
        if (LogicalWidth >= 14)
        {
            var state = g.Save();
            g.TranslateTransform(LogicalWidth / 2f, 26);
            g.RotateTransform(90);
            using var font = new Font("Segoe UI", 10f, GraphicsUnit.Pixel);
            using var label = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
            using var text = new SolidBrush(_theme.Foreground);
            g.DrawString(_target.Length == 0 ? "Add host" : $"{_target} · {_status}", font, text,
                new RectangleF(0, -LogicalWidth / 2f, Math.Max(1, LogicalHeight - 32), LogicalWidth), label);
            g.Restore(state);
        }
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(g, new Rectangle(0, 0, LogicalWidth, LogicalHeight));
    }

    private void DrawCompactMonitor(Graphics g)
    {
        using var title = PaintRoyal(LogicalWidth < 155 ? 10.5f : 13f, FontStyle.Bold);
        using var foreground = new SolidBrush(_theme.Foreground);
        using var format = new StringFormat
        {
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        bool shortPane = LogicalHeight < 145;
        bool narrowPane = StackedFooter;
        int left = narrowPane ? 9 : 18;
        int titleY = narrowPane ? 34 : shortPane ? 9 : 14;
        int statusY = narrowPane ? 58 : shortPane ? 31 : 40;
        int summaryY = FooterBounds().Address.Top - 25;
        g.DrawString(_target, title, foreground,
            new RectangleF(left, titleY, Math.Max(1, LogicalWidth - (narrowPane ? 2 * left : 143)), 23), format);
        float age = (float)(_animationClock.Elapsed.TotalSeconds - _lastEventAnimationSeconds);
        float pulse = MathF.Sin(Math.Clamp(age / .72f, 0, 1) * MathF.PI);
        DrawStatusPill(g, left - 1, statusY - 2, false, pulse, true);
        if (_events.Count > 0 && LogicalWidth >= 190)
        {
            var latest = _events[^1];
            string value = latest.Success ? $"{latest.Latency} ms" : "NO REPLY";
            using var heroFont = PaintRoyal(latest.Success ? 13f : 10f, FontStyle.Bold);
            using var heroBrush = new SolidBrush(latest.Success
                ? _theme.Foreground
                : _theme.Offline);
            var typographic = StringFormat.GenericTypographic;
            SizeF size = g.MeasureString(value, heroFont, PointF.Empty, typographic);
            g.DrawString(value, heroFont, heroBrush, LogicalWidth - left - size.Width,
                statusY + 7 - size.Height / 2f, typographic);
        }
        // Tall, narrow panes (side-by-side mode) have room for a latency graph under the list.
        int listTop = statusY + 22, listBottom = summaryY - 4;
        if (listBottom - listTop >= 230 && LogicalWidth >= 120)
        {
            float chartHeight = Math.Min(118, (listBottom - listTop) * .32f);
            var chart = new RectangleF(left - 2, listBottom - chartHeight, LogicalWidth - 2 * left + 4, chartHeight);
            DrawChart(g, chart);
            listBottom = (int)chart.Top - 8;
        }
        DrawMonitorSummary(g, left, summaryY);
        DrawCompactResponses(g, left, listTop, listBottom, ShowResponseSheen ? Math.Clamp(age / ResponseSheenSeconds, 0, 1) : 1);
    }

    private void DrawMonitorSummary(Graphics g, int left, int top)
    {
        string average = _session.Statistics.AverageLatency is double latency ? $"{latency:0} ms" : "—";
        string loss = $"{_session.Statistics.LossPercent:0}%";
        string interval = $"{_intervalSeconds}s";
        using var summaryFont = PaintInterface(LogicalWidth < 150 ? 8f : 9f);
        using var valueFont = PaintInterface(LogicalWidth < 150 ? 8f : 9f, FontStyle.Bold);
        using var labelFont = PaintInterface(7f, FontStyle.Bold);
        using var muted = new SolidBrush(_theme.Muted);
        using var value = new SolidBrush(_theme.Foreground);
        using var format = new StringFormat
        {
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        int summaryWidth = LogicalWidth - 2 * left;
        var parts = new[] { ("AVG", average), ("LOSS", loss), ("EVERY", interval) };
        var typographic = StringFormat.GenericTypographic;
        float needed = parts.Sum(part => g.MeasureString(part.Item1, labelFont, PointF.Empty, typographic).Width + 4 +
            g.MeasureString(part.Item2, valueFont, PointF.Empty, typographic).Width) + 2 * 16;
        if (needed <= summaryWidth)
        {
            float x = left;
            float baseline = top + 2;
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0)
                {
                    using var dot = new SolidBrush(Color.FromArgb(110, _theme.Muted));
                    g.FillEllipse(dot, x + 6, baseline + 6, 3, 3);
                    x += 16;
                }
                g.DrawString(parts[i].Item1, labelFont, muted, x, baseline + 2.5f, typographic);
                x += g.MeasureString(parts[i].Item1, labelFont, PointF.Empty, typographic).Width + 4;
                g.DrawString(parts[i].Item2, valueFont, value, x, baseline, typographic);
                x += g.MeasureString(parts[i].Item2, valueFont, PointF.Empty, typographic).Width;
            }
            return;
        }
        string summary = $"{average} · {loss} · {interval}";
        g.DrawString(summary, summaryFont, muted, new RectangleF(left, top, summaryWidth, 17), format);
    }

    private void DrawCompactResponses(Graphics g, int left, int top, int bottom, float animation)
    {
        const int rowHeight = 17;
        int count = Math.Min(_events.Count, (bottom - top) / rowHeight);
        if (count <= 0 || _events.Count == 0) return;

        int width = LogicalWidth - 2 * left;
        using var font = PaintInterface(8.5f);
        using var valueFont = PaintInterface(8.5f, FontStyle.Bold);
        using var muted = new SolidBrush(_theme.Muted);
        bool showTime = ShowResponseTimestamps;
        using var alignment = new StringFormat
        {
            Alignment = showTime ? StringAlignment.Far : StringAlignment.Near,
            FormatFlags = StringFormatFlags.NoWrap
        };
        for (int index = 0; index < count; index++)
        {
            var sample = _events[^(index + 1)];
            var bounds = new RectangleF(left, top + index * rowHeight, width, rowHeight);
            Color color = sample.Success ? _theme.Online : _theme.Offline;
            var highlightBounds = new RectangleF(bounds.X, bounds.Y + .5f, bounds.Width, bounds.Height - 2);
            using (var rowPath = DrawingTools.Rounded(highlightBounds, 4))
            using (var highlight = new SolidBrush(Color.FromArgb(index == 0 ? 34 : 20, color)))
                g.FillPath(highlight, rowPath);
            using (var tick = new SolidBrush(color))
                g.FillRectangle(tick, highlightBounds.X, highlightBounds.Y + 3, 2, highlightBounds.Height - 6);
            DrawResponseSheen(g, highlightBounds, animation * count - index, color);
            if (showTime)
                g.DrawString(sample.Time.ToString("HH:mm:ss"), font, muted, bounds.X + 5, bounds.Y);
            using var result = new SolidBrush(DrawingTools.Mix(color, _theme.Foreground, .35f));
            if (!showTime) bounds.X += 5;
            bounds.Width -= 4;
            g.DrawString(sample.Success ? $"{sample.Latency} ms" : "Timeout",
                valueFont, result, bounds, alignment);
        }
    }

    private void DrawMonitor(Graphics g)
    {
        using var titleFont = PaintRoyal(16f, FontStyle.Bold);
        using var foreground = new SolidBrush(_theme.Foreground);
        using var titleFormat = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        bool shortCard = LogicalHeight < 260;
        g.DrawString(_target, titleFont, foreground, new RectangleF(20, 13, LogicalWidth - 148, 30), titleFormat);

        double age = _animationClock.Elapsed.TotalSeconds - _lastEventAnimationSeconds;
        float pulse = MathF.Sin(Math.Clamp((float)(age / .72), 0, 1) * MathF.PI);
        float pillY = shortCard ? 41 : 45;
        DrawStatusPill(g, 20, pillY, false, pulse, false);

        bool hero = LogicalHeight >= 330 && LogicalWidth >= 240;
        float firstY = shortCard ? 66 : 82;
        if (hero)
        {
            firstY = DrawHeroReadout(g, HeaderBottom + 8);
        }
        // Headline readout: the latest response, right-aligned under the card actions.
        else if (_events.Count > 0 && LogicalWidth >= 300)
        {
            var latest = _events[^1];
            using var valueFont = PaintRoyal(15f, FontStyle.Bold);
            using var unitFont = PaintInterface(8.5f, FontStyle.Bold);
            using var valueBrush = new SolidBrush(latest.Success ? _theme.Foreground : _theme.Offline);
            using var unitBrush = new SolidBrush(latest.Success ? _theme.Muted : _theme.Offline);
            var typographic = StringFormat.GenericTypographic;
            string number = latest.Success ? latest.Latency.ToString() : "";
            string unit = latest.Success ? "ms" : "NO REPLY";
            SizeF unitSize = g.MeasureString(unit, unitFont, PointF.Empty, typographic);
            SizeF numberSize = g.MeasureString(number, valueFont, PointF.Empty, typographic);
            float right = LogicalWidth - 22;
            float baseline = pillY + 18;
            g.DrawString(unit, unitFont, unitBrush, right - unitSize.Width, baseline - unitSize.Height, typographic);
            g.DrawString(number, valueFont, valueBrush, right - unitSize.Width - 4 - numberSize.Width,
                baseline - numberSize.Height + 2, typographic);
        }

        var chart = ChartBounds();
        DrawResponseStream(g, firstY, chart.Top - 8);
        DrawChart(g, ChartBounds());
        // The hero already shows average and loss; avoid repeating them.
        if (!(hero && LogicalWidth >= 300)) DrawMonitorSummary(g, 20, FooterBounds().Address.Top - 25);
    }

    // Mission-control hero: the latest latency in large type, with average and loss beside it.
    // Returns the y where the response stream should start.
    private float DrawHeroReadout(Graphics g, float top)
    {
        var typographic = StringFormat.GenericTypographic;
        bool any = _events.Count > 0;
        var latest = any ? _events[^1] : new PingEvent(DateTime.MinValue, false, 0);
        Color status = StatusColor;
        Color heroColor = !any ? _theme.Muted
            : latest.Success ? _theme.Foreground
            : _theme.Offline;
        using var numberFont = PaintRoyal(!any || latest.Success ? 30f : 18f, FontStyle.Bold);
        using var unitFont = PaintInterface(11f, FontStyle.Bold);
        using var captionFont = PaintInterface(7.5f, FontStyle.Bold);
        using var heroBrush = new SolidBrush(heroColor);
        using var muted = new SolidBrush(_theme.Muted);
        string number = !any ? "—" : latest.Success ? latest.Latency.ToString() : "NO REPLY";
        g.DrawString("LATEST RESPONSE", captionFont, muted, 21, top, typographic);
        SizeF numberSize = g.MeasureString(number, numberFont, PointF.Empty, typographic);
        float numberTop = top + 12;
        g.DrawString(number, numberFont, heroBrush, 19, numberTop, typographic);
        if (any && latest.Success)
            g.DrawString("ms", unitFont, muted, 19 + numberSize.Width + 4,
                numberTop + numberSize.Height * .5f, typographic);

        // Right column: average and loss as stacked stat blocks.
        if (LogicalWidth >= 300)
        {
            using var statFont = PaintRoyal(15f, FontStyle.Bold);
            using var statBrush = new SolidBrush(_theme.Foreground);
            using var lossBrush = new SolidBrush(_session.Statistics.LossPercent > 0 ? _theme.Offline : _theme.Foreground);
            string average = _session.Statistics.AverageLatency is double avg ? $"{avg:0} ms" : "—";
            string loss = $"{_session.Statistics.LossPercent:0}%";
            float right = LogicalWidth - 22;
            void Stat(string caption, string value, Brush brush, float x)
            {
                SizeF c = g.MeasureString(caption, captionFont, PointF.Empty, typographic);
                SizeF v = g.MeasureString(value, statFont, PointF.Empty, typographic);
                float w = Math.Max(c.Width, v.Width);
                g.DrawString(caption, captionFont, muted, x - w, top, typographic);
                g.DrawString(value, statFont, brush, x - w, top + 14, typographic);
            }
            Stat("LOSS", loss, lossBrush, right);
            Stat("AVG", average, statBrush, right - 78);
        }
        float bottom = numberTop + numberSize.Height + 6;
        using (var rule = new Pen(DrawingTools.Mix(_shownBody, status, .25f)))
            g.DrawLine(rule, 20, bottom, LogicalWidth - 20, bottom);
        return bottom + 8;
    }

    private RectangleF ChartBounds()
    {
        float bottom = LogicalHeight - 78;
        float height = LogicalHeight >= 380 ? Math.Min(110, 46 + (LogicalHeight - 380) / 4f) : 26;
        return new RectangleF(22, bottom - height, LogicalWidth - 44, height);
    }

    private void DrawResponseStream(Graphics g, float firstY, float bottomY)
    {
        if (_events.Count == 0) return;
        float rowHeight = LogicalHeight < 260 ? 19 : LogicalHeight < 340 ? 26 : 30;
        int maxRows = Math.Max(1, (int)Math.Floor((bottomY - firstY) / rowHeight));
        var visible = _events.TakeLast(maxRows).Reverse().ToArray();
        long latencyScale = Math.Max(10,
            visible.Where(item => item.Success).Select(item => item.Latency).DefaultIfEmpty(10).Max());

        double age = _animationClock.Elapsed.TotalSeconds - _lastEventAnimationSeconds;
        float animation = Math.Clamp((float)(age / .72), 0, 1);
        float eased = animation * animation * animation *
            (animation * (animation * 6 - 15) + 10);
        float pulse = MathF.Sin(animation * MathF.PI);
        using var timeFont = PaintInterface(8.5f);
        using var valueFont = PaintInterface(8.5f, FontStyle.Bold);

        float sheenAnimation = ShowResponseSheen ? Math.Clamp((float)(age / ResponseSheenSeconds), 0, 1) : 1;
        var streamBounds = g.Save();
        g.SetClip(new RectangleF(0, firstY, LogicalWidth, bottomY - firstY), CombineMode.Intersect);
        for (int index = 0; index < visible.Length; index++)
        {
            PingEvent item = visible[index];
            bool newest = index == 0;
            Color eventColor = item.Success ? _theme.Online : _theme.Offline;
            float rowY = firstY + index * rowHeight;
            rowY -= rowHeight * (1 - eased);
            float slide = newest ? 8 * (1 - eased) : 0;
            float rowX = 22 + slide;
            float rowWidth = Math.Max(120, LogicalWidth - 44 - slide);
            int opacity = newest ? (int)(38 + 217 * eased) : 255;

            using (var rowPath = DrawingTools.Rounded(
                new RectangleF(rowX, rowY + 1, rowWidth, rowHeight - 3), 8))
            using (var rowFill = new SolidBrush(Color.FromArgb(22, eventColor)))
            {
                g.FillPath(rowFill, rowPath);

                float sheenProgress = sheenAnimation * visible.Length - index;
                if (sheenProgress is > 0 and < 1)
                {
                    var saved = g.Save();
                    g.SetClip(rowPath, CombineMode.Intersect);
                    DrawResponseSheen(g, new RectangleF(rowX, rowY + 1, rowWidth, rowHeight - 3),
                        sheenProgress, eventColor);
                    g.Restore(saved);
                }
            }

            float middleY = rowY + rowHeight / 2f;
            using var dot = new SolidBrush(Color.FromArgb(opacity, eventColor));
            g.FillEllipse(dot, rowX + 8, middleY - 3, 6, 6);
            if (newest && animation < 1)
            {
                float rippleRadius = 4 + eased * 8;
                using var ripple = new Pen(Color.FromArgb((int)(58 * pulse), eventColor), 1.05f);
                g.DrawEllipse(ripple, rowX + 11 - rippleRadius, middleY - rippleRadius,
                    rippleRadius * 2, rippleRadius * 2);
            }

            using var valueBrush = new SolidBrush(Color.FromArgb(opacity, eventColor));
            if (ShowResponseTimestamps)
            {
                using var timeBrush = new SolidBrush(Color.FromArgb(opacity, _theme.Muted));
                var timeRect = new RectangleF(rowX + 22, rowY + 1, 78, rowHeight - 2);
                g.DrawString(item.Time.ToString("HH:mm:ss"), timeFont, timeBrush, timeRect);
            }

            float trackLeft = rowX + (ShowResponseTimestamps ? 101 : 23);
            float trackRight = rowX + rowWidth - 67;
            float trackWidth = Math.Max(24, trackRight - trackLeft);
            using var track = new Pen(Color.FromArgb(38, _theme.Muted), 1.2f)
            { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(track, trackLeft, middleY, trackLeft + trackWidth, middleY);
            float fraction = item.Success
                ? Math.Clamp(item.Latency / (float)latencyScale, .08f, 1f)
                : 1f;
            if (newest) fraction *= eased;
            float responseRight = trackLeft + trackWidth * fraction;
            using var responseGradient = new LinearGradientBrush(
                new RectangleF(trackLeft, middleY - 2, Math.Max(1, responseRight - trackLeft), 4),
                Color.FromArgb(Math.Max(20, opacity / 2), eventColor),
                Color.FromArgb(opacity, eventColor), LinearGradientMode.Horizontal);
            using var response = new Pen(responseGradient, 2.4f)
            { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(response, trackLeft, middleY, responseRight, middleY);

            if (newest && animation < 1 && fraction > 0)
            {
                float glowRadius = 3.2f + pulse * 1.8f;
                using var barGlow = new SolidBrush(Color.FromArgb((int)(34 * pulse), eventColor));
                using var barCore = new SolidBrush(Color.FromArgb(opacity, eventColor));
                g.FillEllipse(barGlow, responseRight - glowRadius, middleY - glowRadius,
                    glowRadius * 2, glowRadius * 2);
                g.FillEllipse(barCore, responseRight - 1.7f, middleY - 1.7f, 3.4f, 3.4f);
            }

            string value = item.Success ? $"{item.Latency} ms" : "TIMEOUT";
            using var alignment = new StringFormat
            { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
            var valueRect = new RectangleF(rowX + rowWidth - 64, rowY, 58, rowHeight - 2);
            g.DrawString(value, valueFont, valueBrush, valueRect, alignment);
        }
        g.Restore(streamBounds);
    }

    private static void DrawResponseSheen(Graphics g, RectangleF row, float progress, Color accent)
    {
        if (progress is <= 0 or >= 1) return;
        float width = Math.Max(1, row.Width * .55f);
        var sweep = new RectangleF(row.Left - width + (row.Width + width) * Motion.SmoothStep(progress), row.Top, width, row.Height);
        var visible = RectangleF.Intersect(row, sweep);
        if (visible.Width <= 0) return;

        using var sheen = new LinearGradientBrush(sweep, Color.Transparent, Color.Transparent, LinearGradientMode.Horizontal)
        {
            InterpolationColors = new ColorBlend
            {
                Positions = [0, .4f, .58f, 1],
                // A tinted highlight instead of pure white: reads as light on both themes, never as a grey smear.
                Colors = [Color.FromArgb(0, accent), Color.FromArgb(64, accent),
                    Color.FromArgb(118, DrawingTools.Mix(accent, Color.White, .6f)), Color.FromArgb(0, accent)]
            }
        };
        g.FillRectangle(sheen, visible);
    }

    private static readonly Color SparkTeal = Color.FromArgb(20, 184, 166), SparkBlue = Color.FromArgb(59, 130, 246), SparkViolet = Color.FromArgb(139, 92, 246);

    private void DrawChart(Graphics g, RectangleF frame, bool modern = false)
    {
        const int capacity = 30;
        var samples = _history.TakeLast(capacity + 1).ToArray();
        if (samples.Length == 0) return;

        double age = _animationClock.Elapsed.TotalSeconds - _lastEventAnimationSeconds;
        // The line scrolls at a constant speed across the whole interval, so it moves
        // continuously instead of jumping once per sample.
        float progress = Motion.Disabled ? 1 : Math.Clamp((float)(age / ChartScrollSeconds), 0, 1);
        float scaleProgress = Motion.Disabled ? 1 : Motion.SmoothStep((float)(age / Motion.ResponseSeconds));
        float arrival = Motion.Disabled ? 1 : Motion.EaseOutCubic((float)(age / (Motion.ResponseSeconds * .6)));

        long currentMax = samples.TakeLast(capacity).Max() ?? 1;
        long previousMax = samples.Length > 1 ? samples.SkipLast(1).Max() ?? 1 : currentMax;
        // 12% headroom keeps the peak off the top gridline so spikes stay readable.
        // A 10 ms floor keeps sub-10 ms jitter from filling the whole graph and looking alarming.
        float scale = Math.Max(10, previousMax + (currentMax - previousMax) * scaleProgress) * 1.12f;
        if (modern)
        {
            // Modern: a calm, rounded scale (10, 20, 25, 50 ms...) with room above the peak and
            // the average near the middle, so a 10 to 11 ms wobble reads as the small change it is.
            float previousScale = ModernScale(samples.SkipLast(1).TakeLast(capacity));
            float currentScale = ModernScale(samples.TakeLast(capacity));
            scale = previousScale + (currentScale - previousScale) * scaleProgress;
        }

        bool roomy = frame.Height > 30 && !modern;
        float left = frame.Left + 2, right = frame.Right - 2, top = frame.Top + (roomy ? 16 : modern ? 6 : 3), bottom = frame.Bottom - (roomy ? 4 : modern ? 3 : 2);
        float step = (right - left) / (capacity - 1);
        float SampleX(int index) => right - (samples.Length - 1 - index) * step
            + (index == samples.Length - 1 ? 0 : step * (1 - progress));
        Color panelColor = roomy ? DrawingTools.Mix(_shownBody, _theme.Background, .35f) : _shownBody;
        if (roomy)
        {
            // Roomy cards get a framed latency panel with a peak marker and timeout ticks.
            using (var panel = DrawingTools.Rounded(frame, 8))
            using (var panelFill = new SolidBrush(panelColor))
            using (var panelEdge = new Pen(DrawingTools.Mix(_theme.Card, _theme.Border, .7f)))
            {
                g.FillPath(panelFill, panel);
                g.DrawPath(panelEdge, panel);
            }
            using var grid = new Pen(Color.FromArgb(48, _theme.Muted), 1f) { DashPattern = [2f, 4f] };
            g.DrawLine(grid, left + 6, top, right - 6, top);
            g.DrawLine(grid, left + 6, (top + bottom) / 2f, right - 6, (top + bottom) / 2f);
            using var labelFont = PaintInterface(7f, FontStyle.Bold);
            using var labelBrush = new SolidBrush(_theme.Muted);
            long? peak = samples.TakeLast(capacity).Max();
            g.DrawString(peak is long value ? $"LATENCY · PEAK {value} ms" : "LATENCY · NO REPLIES", labelFont, labelBrush, frame.Left + 8, frame.Top + 3,
                StringFormat.GenericTypographic);
            // Timeout ticks ride along with the line instead of jumping once per sample.
            for (int index = 0; index < samples.Length; index++)
            {
                if (samples[index] is not null) continue;
                float x = SampleX(index);
                if (x < left || x > right) continue;
                int alpha = index == samples.Length - 1 ? (int)(170 * arrival) : 170;
                using var miss = new SolidBrush(Color.FromArgb(alpha, _theme.Offline));
                using var tick = DrawingTools.Rounded(new RectangleF(x - 1, bottom - 7, 2, 7), 1);
                g.FillPath(miss, tick);
            }
        }
        if (modern)
        {
            // Modern: packet-loss periods are pale bands with a gap in the line, as on the website.
            // Consecutive losses merge into one band so overlapping slices never darken.
            using var band = new SolidBrush(Color.FromArgb(DarkTheme ? 38 : 26, _theme.Offline));
            for (int index = 0; index < samples.Length; index++)
            {
                if (samples[index] is not null) continue;
                int end = index;
                while (end + 1 < samples.Length && samples[end + 1] is null) end++;
                float bandLeft = Math.Max(frame.Left, SampleX(index) - step / 2);
                float bandRight = Math.Min(frame.Right, SampleX(end) + (end == samples.Length - 1 ? 2 : step / 2));
                if (bandRight > bandLeft)
                    using (var path = DrawingTools.Rounded(new RectangleF(bandLeft, frame.Top, bandRight - bandLeft, frame.Height), 4))
                        g.FillPath(band, path);
                index = end;
            }
        }
        // Guide labels sit at the left and are drawn last, above the history fade and away from the live head.
        var guideLabels = new List<(string Text, float Y)>();
        if (modern && frame.Height >= 56 && frame.Width >= 180)
        {
            // Faint scale line with its value, and dashed average / dotted peak guides.
            var replies = samples.TakeLast(capacity).Where(value => value.HasValue).Select(value => value!.Value).ToArray();
            using var guideFont = PaintInterface(6.5f, FontStyle.Bold);
            using var guideBrush = new SolidBrush(Color.FromArgb(DarkTheme ? 150 : 140, _theme.Muted));
            using var scalePen = new Pen(Color.FromArgb(DarkTheme ? 34 : 26, _theme.Foreground), 1f);
            var typographic = StringFormat.GenericTypographic;
            g.DrawLine(scalePen, left, top, right, top);
            g.DrawLine(scalePen, left, bottom, right, bottom);
            float labelHeight = g.MeasureString("0", guideFont, PointF.Empty, typographic).Height;
            guideLabels.Add(($"{ModernScale(samples.TakeLast(capacity)):0} ms", top + 2));
            if (replies.Length > 0)
            {
                float Y(double value) => bottom - Math.Clamp((float)(value / scale), 0, 1) * (bottom - top);
                double average = replies.Average();
                long peak = replies.Max();
                float avgY = Y(average), peakY = Y(peak);
                using var avgPen = new Pen(Color.FromArgb(DarkTheme ? 90 : 70, SparkBlue), 1f) { DashPattern = [4f, 3f] };
                using var peakPen = new Pen(Color.FromArgb(DarkTheme ? 70 : 55, _theme.Muted), 1f) { DashPattern = [1f, 3f] };
                void Guide(Pen pen, float y, string text)
                {
                    g.DrawLine(pen, left, y, right, y);
                    guideLabels.Add((text, Math.Clamp(y - labelHeight - 1, top + labelHeight + 3, bottom - labelHeight)));
                }
                Guide(avgPen, avgY, $"avg {average:0} ms");
                if (avgY - peakY > labelHeight + 3) Guide(peakPen, peakY, $"max {peak} ms");
            }
        }
        var saved = g.Save();
        g.SetClip(new RectangleF(left, top - 4, right - left + 4, bottom - top + 8), CombineMode.Intersect);
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        Color line = _status == "Offline" ? _theme.Offline : _status == "Online" ? _theme.Online : _theme.Accent;
        using var stroke = new Pen(line, modern ? 2.2f : 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var sparkBrush = new LinearGradientBrush(new RectangleF(left - 1, top, right - left + 2, Math.Max(1, bottom - top)), SparkTeal, SparkViolet, LinearGradientMode.Horizontal)
        {
            InterpolationColors = new ColorBlend { Positions = [0, .5f, 1], Colors = [SparkTeal, SparkBlue, SparkViolet] }
        };
        if (modern) { stroke.Brush = sparkBrush; line = SparkViolet; }
        using var dot = new SolidBrush(line);
        using var fill = new LinearGradientBrush(new PointF(0, top - 1), new PointF(0, bottom + 1),
            Color.FromArgb(modern ? (DarkTheme ? 22 : 14) : DarkTheme ? 64 : 54, modern ? SparkBlue : line), Color.FromArgb(0, modern ? SparkBlue : line));

        var segment = new List<PointF>(capacity + 1);
        PointF? last = null;
        void FinishSegment()
        {
            if (segment.Count == 0) return;
            if (segment.Count == 1)
                g.FillEllipse(dot, segment[0].X - 1.6f, segment[0].Y - 1.6f, 3.2f, 3.2f);
            else
            {
                using var curve = new GraphicsPath();
                // Modern follows the website: crisp straight segments between samples, so nothing
                // is invented between readings. Classic keeps its smooth monotone curve.
                if (modern) curve.AddLines(segment.ToArray());
                else AddMonotoneCurve(curve, segment);
                using var area = (GraphicsPath)curve.Clone();
                area.AddLine(segment[^1].X, segment[^1].Y, segment[^1].X, bottom);
                area.AddLine(segment[^1].X, bottom, segment[0].X, bottom);
                area.CloseFigure();
                g.FillPath(fill, area);
                if (modern)
                {
                    // A faint glow: two wider, low-alpha passes of the same gradient under the line.
                    foreach (var (width, alpha) in new[] { (9f, DarkTheme ? 26 : 16), (5f, DarkTheme ? 46 : 30) })
                    {
                        using var glowBrush = new LinearGradientBrush(new RectangleF(left - 1, top, right - left + 2, Math.Max(1, bottom - top)), SparkTeal, SparkViolet, LinearGradientMode.Horizontal)
                        {
                            InterpolationColors = new ColorBlend { Positions = [0, .5f, 1], Colors = [Color.FromArgb(alpha, SparkTeal), Color.FromArgb(alpha, SparkBlue), Color.FromArgb(alpha, SparkViolet)] }
                        };
                        using var glowPen = new Pen(glowBrush, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
                        g.DrawPath(glowPen, curve);
                    }
                }
                g.DrawPath(stroke, curve);
            }
            segment.Clear();
        }

        for (int index = 0; index < samples.Length; index++)
        {
            if (samples[index] is not long latency)
            {
                FinishSegment();
                continue;
            }
            bool newest = index == samples.Length - 1;
            float x = SampleX(index);
            float y = bottom - Math.Clamp(latency / scale, 0, 1) * (bottom - top);
            // The newest reading eases up (or down) from the previous one instead of popping in.
            if (newest && segment.Count > 0) y = segment[^1].Y + (y - segment[^1].Y) * arrival;
            if (segment.Count > 0 && x - segment[^1].X < .1f) segment[^1] = new PointF(x, y);
            else segment.Add(new PointF(x, y));
            if (newest) last = segment[^1];
        }
        FinishSegment();

        // Soft fade where the history leaves the panel, so the line does not end at a hard cut.
        float fadeWidth = Math.Min(18, (right - left) / 6);
        using (var fade = new LinearGradientBrush(new RectangleF(left - 1, top - 4, fadeWidth + 1, bottom - top + 8),
            panelColor, Color.FromArgb(0, panelColor), LinearGradientMode.Horizontal))
            g.FillRectangle(fade, left - 1, top - 4, fadeWidth, bottom - top + 8);
        if (guideLabels.Count > 0)
        {
            using var guideFont = PaintInterface(6.5f, FontStyle.Bold);
            using var guideBrush = new SolidBrush(Color.FromArgb(DarkTheme ? 160 : 150, _theme.Muted));
            using var plate = new SolidBrush(Color.FromArgb(210, panelColor));
            foreach (var (text, y) in guideLabels)
            {
                SizeF size = g.MeasureString(text, guideFont, PointF.Empty, StringFormat.GenericTypographic);
                g.FillRectangle(plate, left + 1, y, size.Width + 4, size.Height);
                g.DrawString(text, guideFont, guideBrush, left + 3, y, StringFormat.GenericTypographic);
            }
        }

        if (last is PointF head)
        {
            // Live head marker: a solid dot with a halo that breathes once per reply.
            float pulse = Motion.Disabled ? 0 : MathF.Sin(Math.Clamp((float)(age / Motion.ResponseSeconds), 0, 1) * MathF.PI);
            float halo = (roomy ? 5.5f : 4f) + pulse * 2.5f;
            using var glow = new SolidBrush(Color.FromArgb((int)(40 + 40 * pulse), line));
            g.FillEllipse(glow, head.X - halo, head.Y - halo, halo * 2, halo * 2);
            using var ring = new SolidBrush(panelColor);
            float core = roomy ? 3.4f : 2.8f;
            g.FillEllipse(ring, head.X - core - 1.2f, head.Y - core - 1.2f, (core + 1.2f) * 2, (core + 1.2f) * 2);
            g.FillEllipse(dot, head.X - core, head.Y - core, core * 2, core * 2);
        }
        g.Restore(saved);
        if (modern && _chartHoverX is float hoverX && samples.Length > 0)
            DrawChartHover(g, samples, hoverX, SampleX, scale, left, right, top, bottom, line);
    }

    // Modern scale: the next round value above the peak (with headroom) and 1.6x the average.
    private static float ModernScale(IEnumerable<long?> samples)
    {
        var replies = samples.Where(value => value.HasValue).Select(value => value!.Value).ToArray();
        if (replies.Length == 0) return 20;
        double wanted = Math.Max(10, Math.Max(replies.Max() * 1.3, replies.Average() * 1.6));
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(wanted)));
        foreach (double step in new[] { 1, 1.5, 2, 2.5, 3, 4, 5, 6, 8, 10 })
            if (step * magnitude >= wanted - 1e-6) return (float)(step * magnitude);
        return (float)(10 * magnitude);
    }

    private void DrawChartHover(Graphics g, long?[] samples, float hoverX, Func<int, float> sampleX, float scale,
        float left, float right, float top, float bottom, Color line)
    {
        int nearest = 0;
        float best = float.MaxValue;
        for (int i = 0; i < samples.Length; i++)
        {
            float distance = Math.Abs(sampleX(i) - hoverX);
            if (distance < best) { best = distance; nearest = i; }
        }
        float sx = sampleX(nearest);
        if (sx < left - 1 || sx > right + 1) return;
        int fromEnd = samples.Length - 1 - nearest;
        PingEvent? sample = fromEnd < _events.Count ? _events[_events.Count - 1 - fromEnd] : null;
        long? latency = samples[nearest];
        float sy = latency is long value ? bottom - Math.Clamp(value / scale, 0, 1) * (bottom - top) : (top + bottom) / 2;
        using var cross = new Pen(Color.FromArgb(DarkTheme ? 90 : 70, _theme.Foreground), 1f) { DashPattern = [2f, 2f] };
        g.DrawLine(cross, sx, top, sx, bottom);
        Color tone = latency is null ? _theme.Offline : line;
        using (var ring = new SolidBrush(_shownBody)) g.FillEllipse(ring, sx - 4.6f, sy - 4.6f, 9.2f, 9.2f);
        using (var point = new SolidBrush(tone)) g.FillEllipse(point, sx - 3.2f, sy - 3.2f, 6.4f, 6.4f);

        string text = (sample is null ? "" : sample.Time.ToString("HH:mm:ss") + "  ") + (latency is long ms ? $"{ms} ms" : "timeout");
        using var font = new Font(Typography.MonoFamily, 7.8f * 96f / 72f, FontStyle.Bold, GraphicsUnit.Pixel);
        var typographic = StringFormat.GenericTypographic;
        SizeF size = g.MeasureString(text, font, PointF.Empty, typographic);
        float bw = size.Width + 14, bh = size.Height + 8;
        float bx = Math.Clamp(sx - bw / 2, left, Math.Max(left, right - bw));
        float by = sy - bh - 9;
        if (by < top - 28) by = sy + 9;
        var bubble = new RectangleF(bx, by, bw, bh);
        using var path = DrawingTools.Rounded(bubble, 6);
        using (var fill = new SolidBrush(DarkTheme ? Color.FromArgb(240, 30, 27, 58) : Color.FromArgb(245, 22, 19, 47))) g.FillPath(fill, path);
        using var ink = new SolidBrush(latency is null ? Color.FromArgb(251, 113, 133) : Color.White);
        g.DrawString(text, font, ink, bx + 7, by + 4, typographic);
    }

    // Monotone cubic (Fritsch–Carlson) interpolation: a smooth curve through every sample
    // that never overshoots, so a flat run stays flat and a spike never dips below zero.
    private static void AddMonotoneCurve(GraphicsPath path, IReadOnlyList<PointF> points)
    {
        int count = points.Count;
        var slopes = new float[count - 1];
        for (int i = 0; i < count - 1; i++)
        {
            float dx = Math.Max(.001f, points[i + 1].X - points[i].X);
            slopes[i] = (points[i + 1].Y - points[i].Y) / dx;
        }
        var tangents = new float[count];
        tangents[0] = slopes[0];
        tangents[count - 1] = slopes[count - 2];
        for (int i = 1; i < count - 1; i++)
        {
            float a = slopes[i - 1], b = slopes[i];
            if (a * b <= 0) { tangents[i] = 0; continue; }
            float h0 = points[i].X - points[i - 1].X, h1 = points[i + 1].X - points[i].X;
            tangents[i] = 3 * (h0 + h1) / ((2 * h1 + h0) / a + (h1 + 2 * h0) / b);
        }
        for (int i = 0; i < count - 1; i++)
        {
            PointF p0 = points[i], p1 = points[i + 1];
            float third = (p1.X - p0.X) / 3f;
            path.AddBezier(p0,
                new PointF(p0.X + third, p0.Y + tangents[i] * third),
                new PointF(p1.X - third, p1.Y - tangents[i + 1] * third),
                p1);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _responseAnimationTimer.Dispose();
            FrameClock.Untrack(this);
            _backdrop?.Dispose();
            _session.Changed -= SessionChanged;
            _session.Dispose();
            _toolTips.Dispose();
            _addressFont.Dispose();
            _actionFont.Dispose();
            _compactAddressFont.Dispose();
            _compactActionFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
