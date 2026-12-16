using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace PulsePingNative;

internal sealed class TraceRouteDialog : Form
{
    private readonly TextBox _target = new() { PlaceholderText = "Hostname or IP address", AccessibleName = "Trace target" };
    private readonly Button _run = new() { Text = "Trace route", AutoSize = false };
    private readonly Label _status = new() { AutoSize = true, Text = "Ready" };
    private readonly Label _insight = new() { AutoSize = true, Text = "" };
    private readonly LinkLabel _rawToggle = new() { AutoSize = true, Text = "Show raw output" };
    private readonly TextBox _output = new()
    {
        Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, WordWrap = false,
        ScrollBars = ScrollBars.Both, AccessibleName = "Traceroute output", Font = new Font("Consolas", 9.5f)
    };
    private readonly DialogHeader _header;
    private readonly TraceSummary _summary;
    private readonly RouteTimeline _timeline;
    private readonly TableLayoutPanel _root;
    private readonly AppTheme _theme;
    private CancellationTokenSource? _runCancellation;

    internal TraceRouteDialog(AppTheme theme, Func<string, string> resolve)
    {
        SuspendLayout();
        _theme = theme;
        Text = "Traceroute";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(880, 680);
        MinimumSize = new Size(600, 540);
        BackColor = theme.Background;
        ForeColor = theme.Foreground;
        Font = Typography.Interface(9.5f);
        ShowIcon = false;
        ShowInTaskbar = false;
        _output.BackColor = theme.Card;
        _output.ForeColor = theme.Foreground;
        _header = new DialogHeader(theme, "\uE774", "Traceroute",
            "Follow every router your traffic passes through on the way to a host, and see where delay is added.")
            { Dock = DockStyle.Fill, BackColor = theme.Background };
        _summary = new TraceSummary(theme) { Dock = DockStyle.Fill };
        _timeline = new RouteTimeline(theme) { Dock = DockStyle.Fill };

        _root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 6, 16, 12), ColumnCount = 2, RowCount = 7 };
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));   // header
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));       // input
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));   // summary
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // timeline
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));       // insight
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));       // status + raw toggle
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));    // raw output
        Control targetHost = SystemInformation.HighContrast ? _target
            : new InputShell(theme, _target) { Height = 36, Margin = new Padding(3, 5, 8, 8) };
        targetHost.Dock = DockStyle.Fill;
        _root.Controls.Add(_header, 0, 0);
        _root.SetColumnSpan(_header, 2);
        _root.Controls.Add(targetHost, 0, 1);
        _root.Controls.Add(_run, 1, 1);
        _root.Controls.Add(_summary, 0, 2);
        _root.SetColumnSpan(_summary, 2);
        _root.Controls.Add(_timeline, 0, 3);
        _root.SetColumnSpan(_timeline, 2);
        _root.Controls.Add(_insight, 0, 4);
        _root.SetColumnSpan(_insight, 2);
        _root.Controls.Add(_status, 0, 5);
        _root.Controls.Add(_rawToggle, 1, 5);
        _root.Controls.Add(_output, 0, 6);
        _root.SetColumnSpan(_output, 2);
        _output.Visible = false;
        Controls.Add(_root);
        AcceptButton = _run;
        _run.Click += async (_, _) =>
        {
            if (_runCancellation is { } running) running.Cancel();
            else await RunAsync(resolve(_target.Text.Trim()));
        };
        _rawToggle.LinkClicked += (_, _) => ToggleRawOutput();
        StyleChrome(theme);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(false);
    }

    private void ToggleRawOutput()
    {
        bool show = !_output.Visible;
        _output.Visible = show;
        _root.RowStyles[6].Height = show ? 150 * DeviceDpi / 96f : 0;
        _rawToggle.Text = show ? "Hide raw output" : "Show raw output";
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

    private void StyleChrome(AppTheme theme)
    {
        _target.Margin = new Padding(3, 6, 8, 8);
        _target.Font = Typography.Interface(11f);
        _run.Margin = new Padding(3, 5, 3, 8);
        _run.Size = new Size(128, 34);
        _run.Font = Typography.Interface(10f, FontStyle.Bold);
        _insight.Margin = new Padding(3, 10, 3, 0);
        _insight.MaximumSize = new Size(840, 0);
        _status.Margin = new Padding(3, 8, 3, 4);
        _rawToggle.Margin = new Padding(3, 8, 3, 4);
        _rawToggle.Anchor = AnchorStyles.Right;
        _output.BorderStyle = BorderStyle.FixedSingle;
        if (SystemInformation.HighContrast) return;
        _status.ForeColor = theme.Muted;
        _insight.ForeColor = theme.Foreground;
        _rawToggle.LinkColor = theme.Accent;
        _rawToggle.ActiveLinkColor = theme.AccentHover;
        _run.FlatStyle = FlatStyle.Flat;
        _run.UseVisualStyleBackColor = false;
        _run.BackColor = theme.Accent;
        _run.ForeColor = Color.White;
        _run.Cursor = Cursors.Hand;
        _run.FlatAppearance.BorderColor = theme.Accent;
        _run.FlatAppearance.MouseOverBackColor = theme.AccentHover;
    }

    private async Task RunAsync(string host)
    {
        if (!MonitorLibrary.IsHost(host))
        {
            _status.Text = "Enter a valid hostname or IP address.";
            return;
        }

        using var cancel = new CancellationTokenSource();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(75));
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancel.Token, deadline.Token);
        CancellationToken token = lifetime.Token;
        _runCancellation = cancel;
        _run.Text = "Cancel";
        _target.Enabled = false;
        _output.Clear();
        _insight.Text = "";
        _timeline.Start();
        _summary.Reset(host);
        _status.Text = "Resolving target…";
        var started = Stopwatch.StartNew();
        bool finished = false;
        try
        {
            IPAddress address = IPAddress.TryParse(host.Trim('[', ']'), out var parsed)
                ? parsed
                : (await Dns.GetHostAddressesAsync(host, token)).FirstOrDefault()
                    ?? throw new InvalidOperationException("No IP address was returned for the target.");
            token.ThrowIfCancellationRequested();
            _summary.SetTarget(host, address);
            _timeline.SetTarget(address);
            using var process = Process.Start(BuildStartInfo(address))
                ?? throw new InvalidOperationException("Windows could not start traceroute.");
            try
            {
                _status.Text = $"Tracing {address} · up to 24 hops";
                Task<string> errors = process.StandardError.ReadToEndAsync(token);
                while (await process.StandardOutput.ReadLineAsync(token) is { } line)
                {
                    token.ThrowIfCancellationRequested();
                    _output.AppendText(line + Environment.NewLine);
                    if (TraceHop.TryParse(line, address, out var hop))
                    {
                        _timeline.Add(hop);
                        _summary.Update(_timeline.Hops, started.Elapsed);
                        _status.Text = hop.Destination
                            ? $"Reached {address} at hop {hop.Number}."
                            : $"Hop {hop.Number} answered · probing hop {hop.Number + 1}…";
                    }
                }
                string error = await errors;
                await process.WaitForExitAsync(token);
                if (error.Length != 0) _output.AppendText(error);
                finished = process.ExitCode == 0;
                _status.Text = finished ? $"Trace finished in {started.Elapsed.TotalSeconds:0.0} s." : $"Trace ended with exit code {process.ExitCode}.";
            }
            finally
            {
                if (!process.HasExited)
                {
                    try { process.Kill(); }
                    catch (InvalidOperationException) { }
                }
            }
        }
        catch (OperationCanceledException)
        {
            if (!IsDisposed) _status.Text = deadline.IsCancellationRequested ? "Trace timed out." : "Trace cancelled.";
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or SocketException
            or IOException or InvalidOperationException)
        {
            if (!IsDisposed) _status.Text = $"Trace failed. {error.Message}";
        }
        finally
        {
            _runCancellation = null;
            if (!IsDisposed)
            {
                _timeline.Finish();
                _summary.Update(_timeline.Hops, started.Elapsed);
                _insight.Text = DescribeRoute(_timeline.Hops, finished);
                _run.Text = "Trace route";
                _target.Enabled = true;
            }
        }
    }

    // A plain-language reading of the finished route.
    internal static string DescribeRoute(IReadOnlyList<TraceHop> hops, bool finished)
    {
        if (hops.Count == 0) return "";
        var parts = new List<string>();
        var destination = hops.FirstOrDefault(hop => hop.Destination);
        if (destination is not null)
        {
            parts.Add(destination.Average is double rtt
                ? $"Reached the target in {destination.Number} hops with a round trip of about {FormatMs(rtt)}."
                : $"Reached the target in {destination.Number} hops.");
        }
        else
            parts.Add(finished
                ? $"The target did not answer within {hops[^1].Number} hops. It may block traceroute, or traffic stops before it."
                : $"The trace stopped after {hops[^1].Number} hops.");

        var jump = hops.Where(hop => hop.Jump is > 0).MaxBy(hop => hop.Jump);
        if (jump?.Jump is double rise && rise >= 10)
            parts.Add($"The biggest delay is added at hop {jump.Number} (+{FormatMs(rise)}), {(jump.Category == HopCategory.Internet ? "where traffic moves deeper into the internet" : "inside the network")}.");
        int silent = hops.Count(hop => hop.TimedOut);
        if (silent > 0)
            parts.Add(silent == 1
                ? "One router did not answer. That is common: many routers ignore traceroute requests but still forward traffic."
                : $"{silent} routers did not answer. That is common: many routers ignore traceroute requests but still forward traffic.");
        return string.Join(" ", parts);
    }

    internal static string FormatMs(double value) => value < 1 ? "<1 ms" : $"{value:0} ms";

    internal static ProcessStartInfo BuildStartInfo(IPAddress address)
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "tracert.exe"))
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (string argument in new[] { "-d", "-h", "24", "-w", "750", address.ToString() })
            start.ArgumentList.Add(argument);
        return start;
    }

    internal static bool TryReadHop(string line, out int number, out bool timedOut)
    {
        var match = Regex.Match(line, @"^\s*(\d{1,2})\s+(.*)$");
        timedOut = match.Success && Regex.IsMatch(match.Groups[2].Value, @"^\*\s+\*\s+\*");
        number = 0;
        return match.Success && int.TryParse(match.Groups[1].Value, out number) && number is >= 1 and <= 24;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _runCancellation?.Cancel();
        base.Dispose(disposing);
    }

    internal static Font Pixel(float points, FontStyle style = FontStyle.Regular, bool display = false) =>
        new(display ? "Segoe UI Variable Display" : "Segoe UI Variable Text", points * 96f / 72f, style, GraphicsUnit.Pixel);

    internal static Color Warning => Color.FromArgb(214, 140, 20);

    internal static Color LatencyColor(AppTheme theme, double? rtt) => rtt switch
    {
        null => theme.Muted,
        < 40 => theme.Online,
        < 120 => Warning,
        _ => theme.Offline
    };

    // ---------------------------------------------------------------- data

    internal enum HopCategory { Router, Private, Carrier, Internet, Destination, Silent }

    internal sealed class TraceHop
    {
        public int Number { get; init; }
        public double?[] Samples { get; init; } = [];
        public IPAddress? Address { get; init; }
        public bool Destination { get; init; }
        public string? Name { get; set; }
        public double? Jump { get; set; }
        public double Entered { get; set; }
        public bool TimedOut => Address is null && Samples.All(sample => sample is null);
        public double? Average => Samples.Any(sample => sample is not null)
            ? Samples.Where(sample => sample is not null).Average(sample => sample!.Value) : null;
        public int Lost => Samples.Count(sample => sample is null);

        public HopCategory Category =>
            Destination ? HopCategory.Destination
            : TimedOut ? HopCategory.Silent
            : Address is { } address && IsPrivate(address) ? (Number == 1 ? HopCategory.Router : HopCategory.Private)
            : Address is { } carrier && IsCarrier(carrier) ? HopCategory.Carrier
            : HopCategory.Internet;

        public string CategoryLabel => Category switch
        {
            HopCategory.Router => "Your router",
            HopCategory.Private => "Private network",
            HopCategory.Carrier => "Carrier network",
            HopCategory.Destination => "Destination",
            HopCategory.Silent => "No reply",
            _ => "Internet router"
        };

        public static bool TryParse(string line, IPAddress target, out TraceHop hop)
        {
            hop = null!;
            if (!TryReadHop(line, out int number, out _)) return false;
            var match = Regex.Match(line,
                @"^\s*\d{1,2}\s+(?<a><?\s*\d+\s*ms|\*)\s+(?<b><?\s*\d+\s*ms|\*)\s+(?<c><?\s*\d+\s*ms|\*)\s*(?<rest>.*)$");
            var samples = new double?[3];
            IPAddress? address = null;
            if (match.Success)
            {
                samples[0] = Sample(match.Groups["a"].Value);
                samples[1] = Sample(match.Groups["b"].Value);
                samples[2] = Sample(match.Groups["c"].Value);
                foreach (string part in match.Groups["rest"].Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                {
                    string candidate = part.Trim('[', ']');
                    if ((candidate.Contains('.') || candidate.Contains(':')) && IPAddress.TryParse(candidate, out var parsed))
                        address = parsed;
                }
            }
            hop = new TraceHop
            {
                Number = number, Samples = samples, Address = address,
                Destination = address is not null && address.Equals(target)
            };
            return true;
        }

        private static double? Sample(string text)
        {
            if (text.Trim() == "*") return null;
            var digits = Regex.Match(text, @"\d+");
            if (!digits.Success) return null;
            double value = double.Parse(digits.Value, System.Globalization.CultureInfo.InvariantCulture);
            return text.Contains('<') ? Math.Min(value, 1) * .5 : value;
        }

        private static bool IsPrivate(IPAddress address)
        {
            if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal) return true;
            byte[] b = address.GetAddressBytes();
            if (address.AddressFamily == AddressFamily.InterNetworkV6) return (b[0] & 0xFE) == 0xFC;
            return b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168) ||
                   (b[0] == 169 && b[1] == 254) || b[0] == 127;
        }

        private static bool IsCarrier(IPAddress address)
        {
            if (address.AddressFamily != AddressFamily.InterNetwork) return false;
            byte[] b = address.GetAddressBytes();
            return b[0] == 100 && b[1] is >= 64 and <= 127;
        }
    }

    // ---------------------------------------------------------------- summary tiles

    private sealed class TraceSummary : Control
    {
        private readonly AppTheme _theme;
        private string _target = "—", _hops = "—", _roundTrip = "—", _jump = "—", _silent = "—", _elapsed = "—";
        private Color _roundTripColor;

        internal TraceSummary(AppTheme theme)
        {
            _theme = theme;
            DoubleBuffered = true;
            _roundTripColor = theme.Foreground;
            AccessibleName = "Trace summary";
        }

        internal void Reset(string host)
        {
            _target = host; _hops = "0"; _roundTrip = "—"; _jump = "—"; _silent = "0"; _elapsed = "0.0 s";
            _roundTripColor = _theme.Foreground;
            Invalidate();
        }

        internal void SetTarget(string host, IPAddress address)
        {
            _target = host.Equals(address.ToString(), StringComparison.OrdinalIgnoreCase) ? host : $"{address}";
            Invalidate();
        }

        internal void Update(IReadOnlyList<TraceHop> hops, TimeSpan elapsed)
        {
            _hops = hops.Count.ToString();
            var last = hops.LastOrDefault(hop => hop.Average is not null);
            var destination = hops.FirstOrDefault(hop => hop.Destination);
            double? rtt = (destination ?? last)?.Average;
            _roundTrip = rtt is double value ? FormatMs(value) : "—";
            _roundTripColor = rtt is null ? _theme.Foreground : LatencyColor(_theme, rtt);
            var jump = hops.Where(hop => hop.Jump is > 0).MaxBy(hop => hop.Jump);
            _jump = jump?.Jump is double rise ? $"+{FormatMs(rise)} · hop {jump.Number}" : "—";
            _silent = hops.Count(hop => hop.TimedOut).ToString();
            _elapsed = $"{elapsed.TotalSeconds:0.0} s";
            AccessibleDescription = $"Hops {_hops}, round trip {_roundTrip}, biggest jump {_jump}, no reply {_silent}";
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.Background);
            g.ScaleTransform(DeviceDpi / 96f, DeviceDpi / 96f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            float width = Width * 96f / DeviceDpi, height = Height * 96f / DeviceDpi;
            var tiles = new (string Caption, string Value, Color Color)[]
            {
                ("TARGET", _target, _theme.Foreground),
                ("HOPS", _hops, _theme.Foreground),
                ("ROUND TRIP", _roundTrip, _roundTripColor),
                ("BIGGEST JUMP", _jump, _theme.Foreground),
                ("NO REPLY", _silent, _silent is "0" or "—" ? _theme.Foreground : Warning),
                ("ELAPSED", _elapsed, _theme.Foreground)
            };
            int count = width < 640 ? 4 : tiles.Length;
            float gap = 8, tileWidth = (width - 6 - gap * (count - 1)) / count;
            using var caption = Pixel(7.5f, FontStyle.Bold);
            using var value = Pixel(12f, FontStyle.Bold, true);
            using var muted = new SolidBrush(_theme.Muted);
            using var noWrap = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            using var fill = new SolidBrush(_theme.Card);
            using var edge = new Pen(DrawingTools.Mix(_theme.Card, _theme.Border, .8f));
            for (int i = 0; i < count; i++)
            {
                var tile = new RectangleF(3 + i * (tileWidth + gap), 4, tileWidth, height - 10);
                using (var path = DrawingTools.Rounded(tile, 8))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(edge, path);
                }
                g.DrawString(tiles[i].Caption, caption, muted, new RectangleF(tile.X + 12, tile.Y + 9, tile.Width - 20, 14), noWrap);
                using var brush = new SolidBrush(tiles[i].Color);
                g.DrawString(tiles[i].Value, value, brush, new RectangleF(tile.X + 11, tile.Y + 25, tile.Width - 18, 24), noWrap);
            }
        }
    }

    // ---------------------------------------------------------------- route timeline

    private sealed class RouteTimeline : Control
    {
        private const float RowHeight = 66, TopPad = 10, NodeX = 34, JumpSeconds = .55f;
        private readonly AppTheme _theme;
        private readonly List<TraceHop> _hops = [];
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
        private readonly ToolTip _tips = new();
        private IPAddress? _target;
        private bool _running, _started, _follow = true;
        private float _scroll, _scrollTarget;
        private int _hover = -1;
        private double _nextEntry, _lastTick;

        internal IReadOnlyList<TraceHop> Hops => _hops;

        internal RouteTimeline(AppTheme theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            AccessibleName = "Route timeline. Each router on the path to the target is listed with its response times.";
            _timer.Tick += (_, _) =>
            {
                // Time-based easing: scrolling glides at the same speed whatever the tick jitter.
                double now = _clock.Elapsed.TotalSeconds;
                double elapsed = Math.Min(.034, now - _lastTick);
                _lastTick = now;
                float delta = _scrollTarget - _scroll;
                _scroll = Math.Abs(delta) < .5f ? _scrollTarget : Motion.Approach(_scroll, _scrollTarget, elapsed, .075);
                Invalidate();
                if (!_running && Math.Abs(delta) < .5f && _clock.Elapsed.TotalSeconds > _nextEntry + JumpSeconds + .4)
                    _timer.Stop();
            };
        }

        internal void Start()
        {
            _hops.Clear();
            _started = true;
            _running = true;
            _follow = true;
            _scroll = _scrollTarget = 0;
            _nextEntry = _clock.Elapsed.TotalSeconds;
            _timer.Start();
            Invalidate();
        }

        internal void SetTarget(IPAddress target) => _target = target;

        internal void Finish()
        {
            _running = false;
            if (_follow) _scrollTarget = Math.Max(0, TopPad * 2 + (_hops.Count + 1) * RowHeight - LogicalHeight);
            _timer.Start();
            Invalidate();
        }

        internal void Add(TraceHop hop)
        {
            if (_hops.Count > 0 && hop.Number <= _hops[^1].Number) return;
            var previous = _hops.LastOrDefault(item => item.Average is not null);
            if (hop.Average is double rtt && previous?.Average is double before) hop.Jump = rtt - before;
            double now = _clock.Elapsed.TotalSeconds;
            hop.Entered = Math.Max(now, _nextEntry + .2);
            _nextEntry = hop.Entered;
            _hops.Add(hop);
            if (hop.Address is { } address) _ = ResolveNameAsync(hop, address);
            if (_follow) _scrollTarget = MaxScroll;
            _timer.Start();
            Invalidate();
        }

        private async Task ResolveNameAsync(TraceHop hop, IPAddress address)
        {
            try
            {
                var entry = await Dns.GetHostEntryAsync(address).WaitAsync(TimeSpan.FromSeconds(3));
                if (!string.IsNullOrWhiteSpace(entry.HostName) && entry.HostName != address.ToString())
                {
                    hop.Name = entry.HostName;
                    if (!IsDisposed && IsHandleCreated) BeginInvoke(Invalidate);
                }
            }
            catch (Exception error) when (error is SocketException or TimeoutException or ArgumentException or InvalidOperationException) { }
        }

        private float LogicalWidth => Width * 96f / DeviceDpi;
        private float LogicalHeight => Height * 96f / DeviceDpi;
        private int RowCount => _hops.Count + 1 + (_running ? 1 : 0);
        private float ContentHeight => TopPad * 2 + RowCount * RowHeight;
        private float MaxScroll => Math.Max(0, ContentHeight - LogicalHeight);

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            _scrollTarget = Math.Clamp(_scrollTarget - e.Delta / 120f * RowHeight, 0, MaxScroll);
            _follow = _scrollTarget >= MaxScroll - 2;
            _timer.Start();
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            float y = e.Y * 96f / DeviceDpi + _scroll - TopPad;
            int row = (int)Math.Floor(y / RowHeight) - 1;
            int hover = row >= 0 && row < _hops.Count ? row : -1;
            if (hover != _hover)
            {
                _hover = hover;
                _tips.SetToolTip(this, hover >= 0 ? Explain(_hops[hover]) : "");
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnResize(EventArgs e)
        {
            _scrollTarget = _scroll = Math.Clamp(_scroll, 0, MaxScroll);
            base.OnResize(e);
        }

        private static string Explain(TraceHop hop) => hop.Category switch
        {
            HopCategory.Router => "Your own router or gateway. Delay here comes from your local network or Wi-Fi.",
            HopCategory.Private => "A router inside a private network, often your provider's local equipment.",
            HopCategory.Carrier => "Shared carrier network (CGNAT) run by your internet provider.",
            HopCategory.Destination => "The target host answered. This is the end of the route.",
            HopCategory.Silent => "This router did not answer the probe. Many routers ignore traceroute but still forward traffic, so this is usually harmless.",
            _ => "A public internet router on the way to the target."
        };

        private PointF Node(int row) => new(NodeX, TopPad + row * RowHeight + RowHeight / 2f - _scroll);

        private static float Ease(float t) => t < .5f ? 4 * t * t * t : 1 - MathF.Pow(-2 * t + 2, 3) / 2;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.Card);
            g.ScaleTransform(DeviceDpi / 96f, DeviceDpi / 96f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            float width = LogicalWidth, height = LogicalHeight;
            using (var frame = new Pen(DrawingTools.Mix(_theme.Card, _theme.Border, .8f)))
                g.DrawRectangle(frame, 0, 0, width - 1, height - 1);
            if (!_started)
            {
                using var hint = Pixel(10f);
                using var muted = new SolidBrush(_theme.Muted);
                using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("Enter a host above and press Trace route.\nEach router along the way will appear here, in order.",
                    hint, muted, new RectangleF(20, 0, width - 40, height), center);
                return;
            }

            double now = _clock.Elapsed.TotalSeconds;
            double maxAverage = Math.Max(1, _hops.Select(hop => hop.Average ?? 0).DefaultIfEmpty(1).Max());
            var clip = g.Save();
            g.SetClip(new RectangleF(1, 1, width - 2, height - 2));

            // Hover band
            if (_hover >= 0)
            {
                var node = Node(_hover + 1);
                using var band = DrawingTools.Rounded(new RectangleF(8, node.Y - RowHeight / 2f + 4, width - 16, RowHeight - 8), 8);
                using var fill = new SolidBrush(DrawingTools.Mix(_theme.Card, _theme.Accent, .06f));
                g.FillPath(fill, band);
            }

            // Connectors and travelling packet
            for (int i = 0; i < _hops.Count; i++)
            {
                var hop = _hops[i];
                float t = Math.Clamp((float)((now - hop.Entered) / JumpSeconds), 0, 1);
                if (now < hop.Entered) break;
                PointF from = Node(i), to = Node(i + 1);
                Color color = hop.TimedOut ? _theme.Muted : LatencyColor(_theme, hop.Average);
                float eased = Ease(t);
                using var rail = new Pen(Color.FromArgb(hop.TimedOut ? 120 : 200, color), 2.2f)
                    { StartCap = LineCap.Round, EndCap = LineCap.Round };
                if (hop.TimedOut) rail.DashPattern = [2.5f, 3f];
                float startY = from.Y + 15, endY = to.Y - 15;
                g.DrawLine(rail, from.X, startY, to.X, startY + (endY - startY) * eased);
                if (t < 1)
                {
                    // The packet hops along an arc between routers.
                    float y = startY + (endY - startY) * eased;
                    float x = from.X + MathF.Sin(eased * MathF.PI) * 18;
                    using var glow = new SolidBrush(Color.FromArgb(60, color));
                    using var core = new SolidBrush(color);
                    g.FillEllipse(glow, x - 7, y - 7, 14, 14);
                    g.FillEllipse(core, x - 3.5f, y - 3.5f, 7, 7);
                }
            }

            // Origin node
            DrawNode(Node(0), "\uE7F8", _theme.Accent, 1, false, true);
            DrawRowText(Node(0), "This PC", "Starting point", null, null, null, 1);

            for (int i = 0; i < _hops.Count; i++)
            {
                var hop = _hops[i];
                float arrival = (float)((now - hop.Entered - JumpSeconds * .85) / .35);
                if (arrival <= 0) break;
                float appear = Math.Clamp(arrival, 0, 1);
                float pop = appear < 1 ? 1 + MathF.Sin(appear * MathF.PI) * .18f : 1;
                Color color = hop.TimedOut ? _theme.Muted : hop.Destination ? _theme.Online : LatencyColor(_theme, hop.Average);
                var node = Node(i + 1);
                if (node.Y < -RowHeight || node.Y > height + RowHeight) continue;
                DrawNode(node, hop.Number.ToString(), color, pop * Math.Min(1, .6f + appear), hop.TimedOut, false, hop.Destination);
                string title = hop.TimedOut ? "No response" : hop.Name ?? hop.Address?.ToString() ?? "Unknown";
                string detail = hop.TimedOut
                    ? "Router did not answer · usually harmless"
                    : string.Join("   ", new[] { hop.Name is null ? null : hop.Address?.ToString() }
                        .Concat(hop.Samples.Select(sample => sample is double ms ? FormatMs(ms) : "*"))
                        .Where(part => part is not null));
                DrawRowText(node, title, detail, hop, color, maxAverage, appear);
            }

            if (_running)
            {
                var node = Node(_hops.Count + 1);
                float pulse = (float)(now * 1.4 % 1);
                using var ring = new Pen(Color.FromArgb((int)(160 * (1 - pulse)), _theme.Accent), 1.6f);
                float radius = 10 + pulse * 10;
                g.DrawEllipse(ring, node.X - radius, node.Y - radius, radius * 2, radius * 2);
                using var dashed = new Pen(Color.FromArgb(150, _theme.Muted), 1.4f) { DashPattern = [2f, 2.5f] };
                g.DrawEllipse(dashed, node.X - 13, node.Y - 13, 26, 26);
                int next = (_hops.Count == 0 ? 0 : _hops[^1].Number) + 1;
                string dots = new('.', 1 + (int)(now * 2.5 % 3));
                DrawRowText(node, $"Probing hop {next}{dots}", "Sending three probes and waiting for a reply", null, null, null, 1);
            }
            g.Restore(clip);

            // Thin scroll indicator
            if (ContentHeight > height + 1)
            {
                float barHeight = Math.Max(28, height * height / ContentHeight);
                float barY = (height - barHeight) * (_scroll / Math.Max(1, MaxScroll));
                using var bar = DrawingTools.Rounded(new RectangleF(width - 7, barY + 3, 4, barHeight - 6), 2);
                using var barFill = new SolidBrush(Color.FromArgb(90, _theme.Muted));
                g.FillPath(barFill, bar);
            }

            void DrawNode(PointF point, string label, Color color, float scale, bool dashed, bool icon, bool destination = false)
            {
                float r = 14 * scale;
                using var fill = new SolidBrush(destination ? color : DrawingTools.Mix(_theme.Card, color, .14f));
                using var outline = new Pen(color, 1.8f);
                if (dashed) outline.DashPattern = [2.5f, 2f];
                g.FillEllipse(fill, point.X - r, point.Y - r, r * 2, r * 2);
                g.DrawEllipse(outline, point.X - r, point.Y - r, r * 2, r * 2);
                using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                var box = new RectangleF(point.X - r, point.Y - r + .5f, r * 2, r * 2);
                if (icon && CardActionButton.IconFontFamily is string family)
                {
                    using var glyph = new Font(family, 13 * scale, GraphicsUnit.Pixel);
                    using var brush = new SolidBrush(color);
                    g.DrawString(label, glyph, brush, box, center);
                }
                else if (!icon)
                {
                    using var number = Pixel(9f * Math.Max(.7f, scale), FontStyle.Bold);
                    using var brush = new SolidBrush(destination ? Color.White : DrawingTools.Mix(color, _theme.Foreground, .25f));
                    g.DrawString(label, number, brush, box, center);
                }
            }

            void DrawRowText(PointF node, string title, string detail, TraceHop? hop, Color? color, double? maxAverage, float alpha)
            {
                int a = (int)(255 * Math.Clamp(alpha, 0, 1));
                float left = 64;
                bool roomy = width >= 600;
                float right = roomy ? width - 230 : width - 16;
                using var titleFont = Pixel(10.5f, FontStyle.Bold);
                using var detailFont = Pixel(8.75f);
                using var badgeFont = Pixel(7.25f, FontStyle.Bold);
                using var titleBrush = new SolidBrush(Color.FromArgb(a, _theme.Foreground));
                using var mutedBrush = new SolidBrush(Color.FromArgb(a, _theme.Muted));
                using var noWrap = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                var typographic = StringFormat.GenericTypographic;
                float titleY = node.Y - 19;
                using var titleFormat = (StringFormat)StringFormat.GenericTypographic.Clone();
                titleFormat.Trimming = StringTrimming.EllipsisCharacter;
                titleFormat.FormatFlags |= StringFormatFlags.NoWrap;
                SizeF titleSize = g.MeasureString(title, titleFont, PointF.Empty, typographic);
                float titleWidth = Math.Min(titleSize.Width + 2, Math.Max(40, right - left - 120));
                g.DrawString(title, titleFont, titleBrush, new RectangleF(left, titleY + 1, titleWidth, 18), titleFormat);
                if (hop is not null)
                {
                    string badge = hop.CategoryLabel.ToUpperInvariant();
                    SizeF badgeSize = g.MeasureString(badge, badgeFont, PointF.Empty, typographic);
                    var pill = new RectangleF(left + titleWidth + 8, titleY + 1, badgeSize.Width + 14, 16);
                    if (pill.Right < right)
                    {
                        Color tone = hop.Category switch
                        {
                            HopCategory.Destination => _theme.Online,
                            HopCategory.Silent => _theme.Muted,
                            HopCategory.Internet => _theme.Accent,
                            _ => DrawingTools.Mix(_theme.Accent, _theme.Muted, .45f)
                        };
                        using var path = DrawingTools.Rounded(pill, 8);
                        using var pillFill = new SolidBrush(Color.FromArgb(Math.Min(a, 36), tone));
                        g.FillPath(pillFill, path);
                        using var pillText = new SolidBrush(Color.FromArgb(a, DrawingTools.Mix(tone, _theme.Foreground, .2f)));
                        g.DrawString(badge, badgeFont, pillText, pill.X + 7, pill.Y + (16 - badgeSize.Height) / 2f, typographic);
                    }
                }
                g.DrawString(detail, detailFont, mutedBrush, new RectangleF(left, node.Y + 3, right - left, 16), noWrap);
                if (hop is not null && hop.Jump is double jump && jump >= 1)
                {
                    // Delay added by this hop, placed right after its timings.
                    float detailWidth = g.MeasureString(detail, detailFont, PointF.Empty, typographic).Width;
                    using var jumpBrush = new SolidBrush(Color.FromArgb(a, jump >= 20 ? Warning : _theme.Muted));
                    using var jumpFont = Pixel(8.25f, FontStyle.Bold);
                    string text = $"+{FormatMs(jump)} added";
                    float x = left + detailWidth + 14;
                    if (x + 70 < right) g.DrawString(text, jumpFont, jumpBrush, x, node.Y + 5, typographic);
                }

                // Latency bar on the right
                if (!roomy || hop is null || color is not Color tint || maxAverage is not double max) return;
                float barLeft = width - 214, barWidth = 120, barY = node.Y - 3;
                using (var track = DrawingTools.Rounded(new RectangleF(barLeft, barY, barWidth, 6), 3))
                using (var trackFill = new SolidBrush(Color.FromArgb(Math.Min(a, 40), _theme.Muted)))
                    g.FillPath(trackFill, track);
                if (hop.Average is double average)
                {
                    float fraction = (float)Math.Clamp(average / max, .04, 1) * alpha;
                    using var bar = DrawingTools.Rounded(new RectangleF(barLeft, barY, Math.Max(6, barWidth * fraction), 6), 3);
                    using var barFill = new SolidBrush(Color.FromArgb(a, tint));
                    g.FillPath(barFill, bar);
                }
                using var valueFont = Pixel(10f, FontStyle.Bold);
                using var valueBrush = new SolidBrush(Color.FromArgb(a, hop.Average is null ? _theme.Muted : _theme.Foreground));
                string value = hop.Average is double avg ? FormatMs(avg) : "—";
                SizeF valueSize = g.MeasureString(value, valueFont, PointF.Empty, typographic);
                g.DrawString(value, valueFont, valueBrush, width - 20 - valueSize.Width, node.Y - 10, typographic);
                string loss = hop.TimedOut ? "no reply" : hop.Lost > 0 ? $"{hop.Lost}/3 lost" : "avg";
                SizeF lossSize = g.MeasureString(loss, detailFont, PointF.Empty, typographic);
                using var lossBrush = new SolidBrush(Color.FromArgb(a, hop.Lost > 0 && !hop.TimedOut ? Warning : _theme.Muted));
                g.DrawString(loss, detailFont, lossBrush, width - 20 - lossSize.Width, node.Y + 6, typographic);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _tips.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
