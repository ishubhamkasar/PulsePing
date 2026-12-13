using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Net;
using System.Text.RegularExpressions;

namespace PulsePingNative;

internal sealed class TraceRouteDialog : Form
{
    private readonly TextBox _target = new() { PlaceholderText = "Hostname or IP address", AccessibleName = "Trace target" };
    private readonly Button _run = new() { Text = "Trace route", AutoSize = true };
    private readonly Label _status = new() { AutoSize = true, Text = "Ready" };
    private readonly TextBox _output = new()
    {
        Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, WordWrap = false,
        ScrollBars = ScrollBars.Both, AccessibleName = "Traceroute output", Font = new Font("Consolas", 10)
    };
    private readonly HopDiagram _diagram;
    private readonly AppTheme _theme;
    private CancellationTokenSource? _runCancellation;

    internal TraceRouteDialog(AppTheme theme, Func<string, string> resolve)
    {
        SuspendLayout();
        _theme = theme;
        Text = "Traceroute";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(800, 570);
        MinimumSize = new Size(460, 475);
        BackColor = theme.Background;
        ForeColor = theme.Foreground;
        _output.BackColor = theme.Card;
        _output.ForeColor = theme.Foreground;
        _diagram = new HopDiagram(theme) { Dock = DockStyle.Fill };

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 2, RowCount = 4 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 70));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _target.Dock = DockStyle.Fill;
        root.Controls.Add(_target, 0, 0);
        root.Controls.Add(_run, 1, 0);
        root.Controls.Add(_diagram, 0, 1);
        root.SetColumnSpan(_diagram, 2);
        root.Controls.Add(_output, 0, 2);
        root.SetColumnSpan(_output, 2);
        root.Controls.Add(_status, 0, 3);
        root.SetColumnSpan(_status, 2);
        Controls.Add(root);
        AcceptButton = _run;
        _run.Click += async (_, _) =>
        {
            if (_runCancellation is { } running) running.Cancel();
            else await RunAsync(resolve(_target.Text.Trim()));
        };
        StyleChrome(theme);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(false);
    }

    private void StyleChrome(AppTheme theme)
    {
        Font = Typography.Interface(9.5f);
        ShowIcon = false;
        _target.Margin = new Padding(3, 4, 8, 8);
        _run.Margin = new Padding(3, 3, 3, 8);
        _run.MinimumSize = new Size(110, 30);
        _status.Margin = new Padding(3, 8, 3, 0);
        _output.BorderStyle = BorderStyle.FixedSingle;
        if (SystemInformation.HighContrast) return;
        _target.BackColor = theme.Input;
        _target.ForeColor = theme.Foreground;
        _target.BorderStyle = BorderStyle.FixedSingle;
        _status.ForeColor = theme.Muted;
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
        _diagram.Start();
        _status.Text = "Resolving target…";
        try
        {
            IPAddress address = IPAddress.TryParse(host.Trim('[', ']'), out var parsed)
                ? parsed
                : (await Dns.GetHostAddressesAsync(host, token)).FirstOrDefault()
                    ?? throw new InvalidOperationException("No IP address was returned for the target.");
            token.ThrowIfCancellationRequested();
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
                    if (TryReadHop(line, out int number, out bool timedOut))
                        _diagram.Add(number, timedOut, line, address);
                }
                string error = await errors;
                await process.WaitForExitAsync(token);
                if (error.Length != 0) _output.AppendText(error);
                _status.Text = process.ExitCode == 0 ? "Trace finished. Review the hop results." : $"Trace ended with exit code {process.ExitCode}.";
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
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or System.Net.Sockets.SocketException
            or IOException or InvalidOperationException)
        {
            if (!IsDisposed) _status.Text = $"Trace failed. {error.Message}";
        }
        finally
        {
            _runCancellation = null;
            if (!IsDisposed)
            {
                _diagram.Finish();
                _run.Text = "Trace route";
                _target.Enabled = true;
            }
        }
    }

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

    private sealed class HopDiagram : Control
    {
        private const int Columns = 5;
        private const int Rows = 5;
        private const double HopAnimationSeconds = .32;
        private readonly AppTheme _theme;
        private readonly List<RouteHop> _hops = [];
        private readonly Stopwatch _clock = new();
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 30 };
        private bool _running;

        private sealed record RouteHop(int Number, bool Timeout, string Detail, bool Destination, double Entered);

        internal HopDiagram(AppTheme theme)
        {
            _theme = theme;
            DoubleBuffered = true;
            AccessibleName = "Animated network route map. Full hop information is in the trace output.";
            _timer.Tick += (_, _) =>
            {
                Invalidate();
                if (!_running && (_hops.Count == 0 || _clock.Elapsed.TotalSeconds >= _hops[^1].Entered + HopAnimationSeconds))
                    _timer.Stop();
            };
        }

        internal void Start()
        {
            _hops.Clear();
            _clock.Restart();
            _running = true;
            _timer.Start();
            Invalidate();
        }

        internal void Finish() { _running = false; Invalidate(); }

        internal void Add(int number, bool timeout, string output, IPAddress target)
        {
            if (_hops.Count > 0 && number <= _hops[^1].Number) return;
            IPAddress? address = null;
            foreach (string part in output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                if (part.Contains('.') || part.Contains(':'))
                    if (IPAddress.TryParse(part, out var candidate)) address = candidate;

            var timing = Regex.Match(output, @"<?\s*\d+\s*ms\b");
            string detail = timeout ? "Timeout" : timing.Success ? timing.Value.Trim() : address?.ToString() ?? "No timing";
            double entered = _clock.Elapsed.TotalSeconds;
            if (_hops.Count > 0) entered = Math.Max(entered, _hops[^1].Entered + .16);
            _hops.Add(new RouteHop(number, timeout, detail, target.Equals(address), entered));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.Card);
            g.ScaleTransform(DeviceDpi / 96f, DeviceDpi / 96f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float width = Width * 96f / DeviceDpi, height = Height * 96f / DeviceDpi;
            if (width < 80 || height < 120) return;

            bool dark = _theme.Card.GetBrightness() < .45f;
            Color surface = DrawingTools.Mix(_theme.Card, _theme.Accent, dark ? .10f : .055f);
            using var grid = new Pen(Color.FromArgb(dark ? 42 : 23, _theme.Accent));
            using var contour = new Pen(Color.FromArgb(dark ? 62 : 38, _theme.Online));
            using var muted = new SolidBrush(_theme.Muted);
            using var foreground = new SolidBrush(_theme.Foreground);
            using var heading = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel);
            using var label = new Font("Segoe UI", 10, FontStyle.Regular, GraphicsUnit.Pixel);
            using var numberFont = new Font("Segoe UI", 10, FontStyle.Bold, GraphicsUnit.Pixel);
            using var centered = new StringFormat
            {
                Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter
            };
            g.Clear(surface);
            for (int x = 24; x < width; x += 24) g.DrawLine(grid, x, 0, x, height);
            for (int y = 24; y < height; y += 24) g.DrawLine(grid, 0, y, width, y);
            for (int band = 0; band < 6; band++)
            {
                var points = new PointF[13];
                for (int i = 0; i < points.Length; i++)
                {
                    float x = i * width / (points.Length - 1);
                    float y = height * (.18f + .13f * band) + MathF.Sin(i * .48f + band * .48f) * 19;
                    points[i] = new PointF(x, y);
                }
                g.DrawLines(contour, points);
            }

            using var header = new SolidBrush(surface);
            g.FillRectangle(header, 0, 0, width, 37);
            g.DrawString("Route map", heading, foreground, 12, 8);
            string status = _running ? $"{_hops.Count} hops · tracing" : $"{_hops.Count} hops";
            SizeF statusSize = g.MeasureString(status, label);
            g.DrawString(status, label, muted, width - statusSize.Width - 12, 12);

            float mapLeft = 42, mapRight = width - 42;
            float stepX = (mapRight - mapLeft) / (Columns - 1);
            float stepY = (height - 78) / (Rows - 1);
            PointF Position(int number)
            {
                int row = number / Columns, column = number % Columns;
                if (row % 2 != 0) column = Columns - 1 - column;
                return new PointF(mapLeft + column * stepX, 49 + row * stepY);
            }

            double elapsed = _clock.Elapsed.TotalSeconds;
            PointF previous = Position(0);
            PointF packet = previous;
            foreach (var hop in _hops)
            {
                if (elapsed < hop.Entered) break;
                var next = Position(hop.Number);
                float progress = Math.Clamp((float)((elapsed - hop.Entered) / HopAnimationSeconds), 0, 1);
                progress = progress * progress * (3 - 2 * progress);
                packet = new PointF(previous.X + (next.X - previous.X) * progress, previous.Y + (next.Y - previous.Y) * progress);
                Color accent = hop.Timeout ? _theme.Muted : hop.Destination ? _theme.Online : _theme.Accent;
                using var halo = new Pen(Color.FromArgb(38, accent), 8) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                using var line = new Pen(accent, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                if (hop.Timeout) line.DashStyle = DashStyle.Dash;
                g.DrawLine(halo, previous, packet);
                g.DrawLine(line, previous, packet);
                previous = next;
            }

            DrawPin(Position(0), "PC", "This PC", _theme.Accent);
            foreach (var hop in _hops)
            {
                if (elapsed - hop.Entered < HopAnimationSeconds * .6) break;
                Color accent = hop.Timeout ? _theme.Muted : hop.Destination ? _theme.Online : _theme.Accent;
                string detail = hop.Destination ? "Target · " + hop.Detail : hop.Detail;
                DrawPin(Position(hop.Number), hop.Number.ToString(), detail, accent);
            }

            if (_running || (_hops.Count > 0 && elapsed < _hops[^1].Entered + HopAnimationSeconds))
            {
                float pulse = 8 + 4 * (float)((elapsed * 1.7) % 1);
                using var ring = new Pen(Color.FromArgb(105, _theme.Accent), 1.5f);
                using var center = new SolidBrush(_theme.Accent);
                g.DrawEllipse(ring, packet.X - pulse, packet.Y - pulse, pulse * 2, pulse * 2);
                g.FillEllipse(center, packet.X - 3, packet.Y - 3, 6, 6);
            }

            void DrawPin(PointF point, string number, string detail, Color accent)
            {
                using var fill = new SolidBrush(surface);
                using var outline = new Pen(accent, 1.7f);
                var pin = new RectangleF(point.X - 11, point.Y - 11, 22, 22);
                g.FillEllipse(fill, pin);
                g.DrawEllipse(outline, pin);
                g.DrawString(number, numberFont, foreground, pin, centered);
                var caption = new RectangleF(point.X - stepX * .45f, point.Y + 12, stepX * .9f, 15);
                g.DrawString(detail, label, muted, caption, centered);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
