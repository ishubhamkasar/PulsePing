using System.Net;
using System.Net.Mail;
using System.Text.Json;

namespace PulsePingNative;

internal sealed partial class MainForm
{
    private readonly Queue<StatusEntry> _statusHistory = new();
    private readonly ToolTip _alertPopup = new() { IsBalloon = true, ToolTipTitle = "Netping Pro monitor alert" };
    private readonly CancellationTokenSource _toolsLifetime = new();
    private MonitorLibrary? _library;
    private ProbeLog? _probeLog;
    private bool _stoppingLog;
    private bool _closingLog;
    private int _alertThreshold = 2;
    private bool _popupAlerts;
    private bool _sendingEmail;
    private DateTime _lastEmailUtc;
    private EmailRelay? _emailRelay;

    private sealed record EmailRelay(string Server, int Port, MailAddress Sender, MailAddress Recipient, string User, string Password);

    private MonitorLibrary Library
    {
        get
        {
            if (_library is not null) return _library;
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Netping Pro", "monitor-library.json");
            var library = new MonitorLibrary(path);
            try { library.Load(); }
            catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { }
            return _library = library;
        }
    }

    private string ResolveMonitorAlias(string input) => _library?.Resolve(input) ?? input;

    private void AddToolMenuItems(ContextMenuStrip menu)
    {
        menu.Items.Add("Status history…", null, (_, _) => ShowStatusHistory()).Tag = "\uE81C";
        menu.Items.Add("Alerts…", null, (_, _) => ConfigureAlerts()).Tag = "\uEA8F";
        menu.Items.Add(_probeLog is null ? "Start probe logging…" : "Stop probe logging",
            null, async (_, _) => await ToggleLoggingAsync()).Tag = _probeLog is null ? "\uE7C8" : "\uE71A";
        menu.Items.Add("Aliases…", null, (_, _) => ShowAliases()).Tag = "\uE8EC";
        menu.Items.Add("Favorite sets…", null, (_, _) => ShowFavorites()).Tag = "\uE734";
        menu.Items.Add("Traceroute…", null, (_, _) =>
        {
            using var dialog = new TraceRouteDialog(_theme, input =>
                ReadLibrary() ? ResolveMonitorAlias(input) : input);
            dialog.ShowDialog(this);
        }).Tag = "\uE774";
        menu.Items.Add(new ToolStripSeparator());
    }

    private bool ReadLibrary()
    {
        try { _ = Library; return true; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            ShowToolError("Could not read the monitor library. Existing data was preserved.");
            return false;
        }
    }

    private void ShowToolError(string text) =>
        MessageBox.Show(this, text, "Netping Pro", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private void OnMonitorSample(MonitorCard card, PingEvent sample)
    {
        string host = card.Address;
        if (!_stoppingLog && _probeLog is { } log &&
            !log.TryWrite(new ProbeLogEntry(sample.Time, host, sample.Success, sample.Success ? sample.Latency : null)))
        {
            log.Stop();
            _probeLog = null;
            NotifyTool("Probe logging stopped because the writer could not keep up or the file became unavailable.");
        }

        var (transition, alert) = card.History.Record(host, sample, _alertThreshold);
        if (transition is not null)
        {
            AddHistory(transition);
            if (IsHandleCreated && !_hostsClosed) _statusToast.ShowStatus(transition);
        }
        _pingLog.Add(host, sample, card);
        if (_hosts.Find(card)?.Window?.PingLog is { } windowLog) windowLog.Add(host, sample, card);
        if (alert is null || (!_popupAlerts && _emailRelay is null)) return;

        AddHistory(new StatusEntry(sample.Time, host, alert == "Unreachable"
            ? "Alert · loss threshold reached" : "Alert · recovered"));
        if (_popupAlerts) NotifyTool($"{host} · {alert}");
        if (_emailRelay is { } relay && alert == "Unreachable")
            _ = SendAlertAsync(relay, host);
    }

    private void AddHistory(StatusEntry entry)
    {
        _statusHistory.Enqueue(entry);
        if (_statusHistory.Count > 1000) _statusHistory.Dequeue();
    }

    private void NotifyTool(string message)
    {
        if (!IsDisposed && IsHandleCreated)
            _alertPopup.Show(message, this, _menuButton.Left - Dpi(180), _toolbar.Height, 6500);
    }

    private async Task SendAlertAsync(EmailRelay relay, string host)
    {
        DateTime now = DateTime.UtcNow;
        if (_sendingEmail || now - _lastEmailUtc < TimeSpan.FromSeconds(30))
        {
            AddHistory(new StatusEntry(DateTime.Now, host, "Email skipped · rate limit"));
            return;
        }

        _sendingEmail = true;
        _lastEmailUtc = now;
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(_toolsLifetime.Token);
            deadline.CancelAfter(TimeSpan.FromSeconds(20));
            using var message = new MailMessage(relay.Sender, relay.Recipient)
            {
                Subject = "Netping Pro monitor alert",
                Body = $"{host} reached the configured consecutive probe failure threshold."
            };
            using var smtp = new SmtpClient(relay.Server, relay.Port) { EnableSsl = true };
            if (relay.User.Length != 0) smtp.Credentials = new NetworkCredential(relay.User, relay.Password);
            await smtp.SendMailAsync(message, deadline.Token);
            if (!IsDisposed) AddHistory(new StatusEntry(DateTime.Now, host, "Alert email sent"));
        }
        catch (Exception error) when (error is SmtpException or InvalidOperationException or OperationCanceledException)
        {
            if (!IsDisposed && !_toolsLifetime.IsCancellationRequested)
            {
                AddHistory(new StatusEntry(DateTime.Now, host, "Alert email failed"));
                NotifyTool("Alert email failed. Check the STARTTLS relay configuration.");
            }
        }
        finally { _sendingEmail = false; }
    }

    private void ConfigureAlerts()
    {
        using var dialog = new MonitorToolDialog("Monitor alerts", _theme, new Size(600, 640),
            "\uEA8F", "Choose when an outage counts, and how you want to be told about it.");
        var threshold = new NumericUpDown { Minimum = 1, Maximum = 60, Value = _alertThreshold };
        var popup = new CheckBox { Text = "Show desktop alerts for outages and recovery", Checked = _popupAlerts, AutoSize = true };
        var email = new CheckBox { Text = "Email outage alerts via a STARTTLS relay", Checked = _emailRelay is not null, AutoSize = true };
        dialog.Add("Consecutive failures", threshold);
        dialog.Add("", popup);
        dialog.Add("", email);
        var server = dialog.AddText("SMTP relay", _emailRelay?.Server ?? "");
        var port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = _emailRelay?.Port ?? 587 };
        dialog.Add("SMTP port", port);
        var sender = dialog.AddText("Sender", _emailRelay?.Sender.Address ?? "");
        var recipient = dialog.AddText("Recipient", _emailRelay?.Recipient.Address ?? "");
        var user = dialog.AddText("SMTP username (optional)", _emailRelay?.User ?? "");
        var password = dialog.AddText("SMTP password", _emailRelay?.Password ?? "");
        password.UseSystemPasswordChar = true;
        dialog.AddNote("Email includes the monitored address. Settings and relay credentials apply only to this session. Outage emails are limited to one every 30 seconds.");
        dialog.AddButton("Apply", () =>
        {
            EmailRelay? relay = null;
            if (email.Checked)
            {
                if (!MonitorLibrary.IsHost(server.Text.Trim()) || !MailAddress.TryCreate(sender.Text.Trim(), out var from) ||
                    !MailAddress.TryCreate(recipient.Text.Trim(), out var to))
                {
                    ShowToolError("Enter a valid SMTP relay, sender and recipient.");
                    return;
                }
                relay = new EmailRelay(server.Text.Trim(), (int)port.Value, from, to, user.Text.Trim(), password.Text);
            }
            _alertThreshold = (int)threshold.Value;
            _popupAlerts = popup.Checked;
            _emailRelay = relay;
            foreach (var host in _hosts.All) host.Card.History.Reset(host.Card.Address);
            dialog.Close();
        });
        dialog.ShowDialog(this);
    }

    private void ShowStatusHistory()
    {
        using var dialog = new MonitorToolDialog("Status history", _theme, new Size(760, 520),
            "\uE81C", "Every time a host went up or down, newest first.");
        var list = new ListView { View = View.Details, FullRowSelect = true, HideSelection = false };
        list.Columns.Add("Time", 155);
        list.Columns.Add("Host", 220);
        list.Columns.Add("Status", 230);
        dialog.AddList(list);
        StatusEntry? displayedLatest = null;
        void Refresh()
        {
            var latest = _statusHistory.LastOrDefault();
            if (ReferenceEquals(displayedLatest, latest)) return;
            displayedLatest = latest;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var entry in _statusHistory.Reverse())
                list.Items.Add(new ListViewItem([entry.Time.ToString("g"), entry.Host, entry.Status]));
            list.EndUpdate();
        }
        Refresh();
        using var timer = new System.Windows.Forms.Timer { Interval = 1500 };
        timer.Tick += (_, _) => Refresh();
        timer.Start();
        dialog.ShowDialog(this);
    }

    private async Task ToggleLoggingAsync()
    {
        if (_probeLog is { } existing)
        {
            if (_stoppingLog) return;
            _stoppingLog = true;
            existing.Stop();
            try { await existing.Completion; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            { if (!IsDisposed) ShowToolError("The probe log could not be completed."); }
            finally { _stoppingLog = false; }
            return;
        }

        using var picker = new SaveFileDialog
        {
            Title = "Create a new probe log", Filter = "JSON Lines (*.jsonl)|*.jsonl",
            FileName = $"netping-probes-{DateTime.Now:yyyyMMdd-HHmmss}.jsonl"
        };
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var log = new ProbeLog(picker.FileName);
            _probeLog = log;
            _ = WatchProbeLogAsync(log);
            NotifyTool("Logging accepted probes to the selected file.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { ShowToolError("Could not create the probe log. Choose a writable location and a new file name."); }
    }

    private async Task WatchProbeLogAsync(ProbeLog log)
    {
        try { await log.Completion; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            if (!IsDisposed) NotifyTool("The probe log stopped. Check disk space or start a new log.");
        }
        finally
        {
            if (ReferenceEquals(_probeLog, log)) _probeLog = null;
        }
    }

    private async void FinishLoggingOnClose(object? sender, FormClosingEventArgs e)
    {
        if (_probeLog is not { } log || log.Completion.IsCompleted || e.Cancel) return;
        e.Cancel = true;
        if (_closingLog) return;
        _closingLog = true;
        _stoppingLog = true;
        log.Stop();
        try { await log.Completion.WaitAsync(TimeSpan.FromSeconds(2)); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or TimeoutException) { }
        if (ReferenceEquals(_probeLog, log)) _probeLog = null;
        if (!IsDisposed) BeginInvoke(Close);
    }

    private void ShowAliases()
    {
        if (!ReadLibrary()) return;
        using var dialog = new MonitorToolDialog("Host aliases", _theme, new Size(620, 540),
            "\uE8EC", "Give hosts short names you can type instead of the full address.");
        var list = new ListBox { AccessibleName = "Saved host aliases" };
        dialog.AddList(list);
        var name = dialog.AddText("Alias");
        var address = dialog.AddText("Hostname or IP");
        void Refresh()
        {
            list.Items.Clear();
            foreach (var key in Library.Aliases.Keys.Order(StringComparer.OrdinalIgnoreCase)) list.Items.Add(key);
        }
        Refresh();
        list.SelectedIndexChanged += (_, _) =>
        {
            if (list.SelectedItem is not string selected) return;
            name.Text = selected;
            address.Text = Library.Aliases[selected];
        };
        dialog.AddNote("Type a saved alias into a monitor or traceroute to resolve its target. Existing probes keep their current target until you restart them.");
        dialog.AddButton("Save alias", () =>
        {
            string key = name.Text.Trim(), target = address.Text.Trim();
            if (!MonitorLibrary.ValidName(key) || !MonitorLibrary.IsHost(target) ||
                System.Net.IPAddress.TryParse(key, out _) || (Library.Aliases.Count >= 128 && !Library.Aliases.ContainsKey(key)))
            {
                ShowToolError("Enter an alias of up to 64 characters and a valid host. The library holds 128 aliases.");
                return;
            }
            Library.Aliases.TryGetValue(key, out string? prior);
            Library.Aliases[key] = target;
            if (SaveLibrary(() => { if (prior is null) Library.Aliases.Remove(key); else Library.Aliases[key] = prior; })) Refresh();
        });
        dialog.AddButton("Remove selected", () =>
        {
            if (list.SelectedItem is not string key) return;
            string removed = Library.Aliases[key];
            Library.Aliases.Remove(key);
            if (SaveLibrary(() => Library.Aliases.Add(key, removed))) Refresh();
        });
        dialog.ShowDialog(this);
    }

    private void ShowFavorites()
    {
        if (!ReadLibrary()) return;
        using var dialog = new MonitorToolDialog("Favorite sets", _theme, new Size(620, 500),
            "\uE734", "Save the hosts you watch together and reopen them in one step.");
        var list = new ListBox { AccessibleName = "Favorite sets" };
        dialog.AddList(list);
        var name = dialog.AddText("Set name");
        void Refresh()
        {
            list.Items.Clear();
            foreach (var set in Library.Favorites) list.Items.Add(set.Name);
        }
        Refresh();
        list.SelectedIndexChanged += (_, _) => { if (list.SelectedItem is string selected) name.Text = selected; };
        dialog.AddNote("Loading replaces the current dashboard. Saved hosts open paused so you can review them before starting.");
        dialog.AddButton("Save current hosts", () =>
        {
            string key = name.Text.Trim();
            var hosts = _hosts.All.Select(item => item.Card.GetFavoriteDefinition())
                .Where(host => !string.IsNullOrWhiteSpace(host.Address)).ToArray();
            int existing = Library.Favorites.FindIndex(set => set.Name.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (!MonitorLibrary.ValidName(key) || hosts.Length is < 1 or > 64 || !hosts.All(MonitorLibrary.ValidDefinition) ||
                (existing < 0 && Library.Favorites.Count >= 32))
            {
                ShowToolError("Enter a set name and configure 1–64 valid hosts. The library holds 32 sets.");
                return;
            }
            var item = new FavoriteSet(key, hosts);
            if (existing < 0)
            {
                Library.Favorites.Add(item);
                if (SaveLibrary(() => Library.Favorites.Remove(item))) Refresh();
                return;
            }
            if (MessageBox.Show(dialog, $"Replace the saved set '{key}'?", "Favorite sets",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            var prior = Library.Favorites[existing];
            Library.Favorites[existing] = item;
            if (SaveLibrary(() => Library.Favorites[existing] = prior)) Refresh();
        });
        dialog.AddButton("Load selected", () =>
        {
            if (list.SelectedIndex < 0) return;
            var set = Library.Favorites[list.SelectedIndex];
            if (MessageBox.Show(dialog, $"Replace the dashboard with '{set.Name}'?", "Favorite sets",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            ReplaceHosts(set.Hosts.Select(host => host with { Paused = true }));
            dialog.Close();
        });
        dialog.AddButton("Remove selected", () =>
        {
            int index = list.SelectedIndex;
            if (index < 0) return;
            var removed = Library.Favorites[index];
            Library.Favorites.RemoveAt(index);
            if (SaveLibrary(() => Library.Favorites.Insert(index, removed))) Refresh();
        });
        dialog.ShowDialog(this);
    }

    private void ChooseTheme(bool dark)
    {
        CrossFade.Run(this, () => ApplyTheme(Themes.For(_style, dark)));
        PersistSettings(_settings with { DarkTheme = dark });
    }

    // The toolbar theme button: Modern, Classic or Native, then light or dark, each one click.
    private void ShowThemeMenu()
    {
        var menu = new ContextMenuStrip { Font = Typography.Interface(9.5f) };
        foreach (var item in StyleMenuItems()) menu.Items.Add(item);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Light", null, (_, _) => ChooseTheme(dark: false)) { Tag = "\uE706", Checked = !_theme.IsDark });
        menu.Items.Add(new ToolStripMenuItem("Dark", null, (_, _) => ChooseTheme(dark: true)) { Tag = "\uE708", Checked = _theme.IsDark });
        MenuGlyphs.Style(menu, _theme);
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(_themeButton, new Point(0, _themeButton.Height + Dpi(4)));
    }

    private IEnumerable<ToolStripItem> StyleMenuItems() =>
        new[] { (VisualStyle.Modern, "Modern", "\uE790"), (VisualStyle.Classic, "Classic", "\uE9D2"), (VisualStyle.Native, "Native", "\uE7F4") }
            .Select(entry => new ToolStripMenuItem(entry.Item2, null, (_, _) => ChooseStyle(entry.Item1)) { Tag = entry.Item3, Checked = _style == entry.Item1 });

    private void ChooseStyle(VisualStyle style)
    {
        if (style == _style) return;
        ApplyVisualStyle(style, _theme.IsDark);
        PersistSettings(_settings with { Style = style });
    }

    // A small chevron on the right of the theme button marks the part that opens the menu.
    private void DrawThemeChevron(Graphics g)
    {
        if (CardActionButton.IconFontFamily is not string family) return;
        using var font = new Font(family, 6.5f, FontStyle.Regular, GraphicsUnit.Point);
        const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter;
        TextRenderer.DrawText(g, "\uE70D", font, new Rectangle(_themeButton.Width - Dpi(17), 0, Dpi(12), _themeButton.Height), _theme.Muted, flags);
    }

    // Switches between Modern, Classic and Native live, cross-fading from the old look.
    private void ApplyVisualStyle(VisualStyle style, bool dark)
    {
        CrossFade.Run(this, () =>
        {
            _style = style;
            UpdatePingLogFit();
            foreach (var host in _hosts.All) host.Card.SetVisualStyle(style);
            ApplyTheme(Themes.For(style, dark));
            LayoutCards();
        });
    }

    // Saves app preferences when this window owns a settings file. Failure keeps the
    // in-memory choice for this session and tells the user once.
    private void PersistSettings(AppSettings settings)
    {
        _settings = settings.Normalized();
        if (_settingsPath is null) return;
        try { _settings.Save(_settingsPath); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ShowToolError("Could not save settings. They apply to this session only.");
        }
    }

    private void ShowAppSettings()
    {
        using var dialog = new MonitorToolDialog("Settings", _theme, new Size(580, 500),
            "", "Defaults for new monitors and how Netping Pro looks.");
        var interval = new NumericUpDown { Minimum = 1, Maximum = 60, Value = _settings.DefaultIntervalSeconds };
        var timeout = new NumericUpDown { Minimum = 100, Maximum = 5000, Increment = 100, Value = _settings.DefaultTimeoutMs };
        var applyAll = new CheckBox { Text = "Also apply interval and timeout to the current monitors", AutoSize = true };
        Action? restyle = null;
        var styles = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty, Padding = Padding.Empty };
        RadioButton Style(string text, VisualStyle style, string tip)
        {
            var radio = new RadioButton
            {
                Text = text, AutoSize = true, Checked = _style == style, Tag = style,
                Margin = new Padding(0, 2, 18, 2), ForeColor = _theme.Foreground, AccessibleDescription = tip
            };
            styles.Controls.Add(radio);
            return radio;
        }
        Style("Modern", VisualStyle.Modern, "Rounded cards, live packet path, gradient sparkline and a ping log.");
        Style("Classic", VisualStyle.Classic, "The Netping Pro 3.0 dashboard with reply history and status bands.");
        Style("Native", VisualStyle.Native, "Windows system colours and plain, square controls.");
        var dark = new CheckBox { Text = "Use the dark theme", AutoSize = true, Checked = _theme.IsDark };
        dialog.Add("Ping interval (seconds)", interval);
        dialog.Add("Timeout (milliseconds)", timeout);
        dialog.Add("", applyAll);
        dialog.Add("Visual style", styles);
        styles.BackColor = _theme.Background;
        dialog.Add("", dark);
        dialog.AddNote("New monitors start with these values; each monitor can still be tuned from its own settings button. One second is the default interval. Visual style and theme apply immediately.");
        dialog.AddButton("Save", () =>
        {
            var style = styles.Controls.OfType<RadioButton>().FirstOrDefault(radio => radio.Checked)?.Tag is VisualStyle picked ? picked : _style;
            var updated = _settings with
            {
                DefaultIntervalSeconds = (int)interval.Value,
                DefaultTimeoutMs = (int)timeout.Value,
                DarkTheme = dark.Checked,
                Style = style
            };
            if (applyAll.Checked)
                foreach (var host in _hosts.All) host.Card.ApplyDefaults(updated.DefaultIntervalSeconds, updated.DefaultTimeoutMs);
            else
                foreach (var host in _hosts.All.Where(item => item.Card.Address.Length == 0))
                    host.Card.ApplyDefaults(updated.DefaultIntervalSeconds, updated.DefaultTimeoutMs);
            dialog.Close();
            // Restyle once the dialog is gone, so the cross-fade snapshot shows only the dashboard.
            if (style != _style || updated.DarkTheme != _theme.IsDark) restyle = () => ApplyVisualStyle(style, updated.DarkTheme);
            PersistSettings(updated);
        });
        dialog.ShowDialog(this);
        if (restyle is not null) { Update(); restyle(); }
    }

    private bool SaveLibrary(Action rollback)
    {
        try { Library.Save(); return true; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            rollback();
            ShowToolError("Could not save the monitor library. The previous entries were restored.");
            return false;
        }
    }
}
