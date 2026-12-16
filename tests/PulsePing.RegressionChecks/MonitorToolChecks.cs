using System.Net;
using System.Net.NetworkInformation;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using PulsePingNative;

namespace PulsePingChecks;

internal static partial class Checks
{
    private static (string, Action)[] MonitorToolChecks() =>
    [
        ("Word, text and Excel files scan unique addresses and append paused hosts", () =>
        {
            using var text = new MemoryStream(Encoding.UTF8.GetBytes("Ping 127.0.0.1. Repeat 127.0.0.1; IPv6 [::1]. Invalid 999.0.0.1."));
            Assert(HostFiles.ScanAddresses(text, ".txt").SequenceEqual(["127.0.0.1", "::1"]), "Text scan did not validate or deduplicate addresses.");

            using var word = new MemoryStream();
            using (var archive = new ZipArchive(word, ZipArchiveMode.Create, leaveOpen: true))
            using (var writer = new StreamWriter(archive.CreateEntry("word/document.xml").Open()))
                writer.Write("""
                    <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
                      <w:body><w:p><w:r><w:t>192.0.</w:t></w:r><w:r><w:t>2.12</w:t></w:r></w:p></w:body>
                    </w:document>
                    """);
            word.Position = 0;
            Assert(HostFiles.ScanAddresses(word, ".docx").SequenceEqual(["192.0.2.12"]), "Split Word runs were not joined.");

            HostDefinition[] hosts = [new("192.0.2.12", 7, 1200, true), new("::1", 1, 900, false)];
            using var workbook = new MemoryStream();
            HostFiles.Export(workbook, hosts, ".xlsx");
            workbook.Position = 0;
            var addresses = HostFiles.ScanAddresses(workbook, ".xlsx");
            Assert(addresses.SequenceEqual(["192.0.2.12", "::1"]), "Excel exports could not be read back.");
            using var textExport = new MemoryStream();
            HostFiles.Export(textExport, hosts, ".txt");
            Assert(Encoding.UTF8.GetString(textExport.ToArray()).Contains("192.0.2.12\t7\t1200\tYes"),
                "Text export lost host settings.");

            using var form = new MainForm();
            Call(form, "AppendScannedHosts", new object[] { addresses });
            Assert(Cards(form).Count == 2 && Cards(form).All(card => card.GetDefinition().Paused) &&
                ControlledPing.Requests.Count == 0, "Document import did not reuse empty slots or sent a probe.");
        }),
        ("desktop status strips stack and dismiss independently", () =>
        {
            using var stack = new HostStatusToast();
            stack.ShowStatus(new StatusEntry(DateTime.Now, "127.0.0.1", "Offline"));
            stack.ShowStatus(new StatusEntry(DateTime.Now, "127.0.0.2", "Online"));
            var visible = Field<List<HostStatusToastWindow>>(stack, "_visible");
            Assert(visible.Count == 2, "The second transition replaced the first strip.");
            var down = visible[0];
            var up = visible[1];
            var workArea = Screen.PrimaryScreen!.WorkingArea;
            Assert(down.Visible && down.AccessibleName == "127.0.0.1 is down" &&
                up.Visible && up.AccessibleName == "127.0.0.2 is up", "A transition failed to show.");
            Assert(down.TopMost && !down.ShowInTaskbar && down.Owner is null &&
                workArea.Contains(down.Bounds) && workArea.Right - down.Right == workArea.Bottom - down.Bottom &&
                up.Bottom < down.Top && up.Right == down.Right,
                "Status strips are not stacked at the desktop corner.");
            Assert(Field<System.Windows.Forms.Timer>(down, "_dismissTimer").Interval == 30_000,
                "The strip does not have a 30-second timeout.");
            Call(stack, "Dismiss", down);
            Assert(down.IsDisposed && up.Visible && workArea.Right - up.Right == workArea.Bottom - up.Bottom,
                "Dismissing a strip also removed or failed to reposition the other strip.");
            stack.ShowStatus(new StatusEntry(DateTime.Now, "127.0.0.1", "Online"));
            Assert(visible.Count == 2 && visible[1].AccessibleName == "127.0.0.1 is up",
                "A subsequent change did not add a new strip.");
            for (int index = 3; index <= 10; index++)
                stack.ShowStatus(new StatusEntry(DateTime.Now, $"127.0.0.{index}", "Offline"));
            Assert(visible.Count == 4, "A burst exceeded the four-notification limit.");
            var oldest = visible[0];
            Call(stack, "Dismiss", oldest);
            Assert(oldest.IsDisposed && visible.Count == 4 &&
                visible[^1].AccessibleName == "127.0.0.5 is down",
                "Dismissal did not promote the next queued notification within the limit.");
        }),
        ("status changes and alerts follow accepted probe transitions only", () =>
        {
            using var form = new MainForm();
            var card = Card();
            form.RegisterCard(card);
            var history = Field<Queue<StatusEntry>>(form, "_statusHistory");
            Set(form, "_popupAlerts", true);
            var pending = Probe(card);
            Finish(pending, 0);
            pending = Probe(card);
            Finish(pending, 1, IPStatus.TimedOut);
            Assert(history.Count == 0, "A single result triggered a status notification.");
            pending = Probe(card);
            Finish(pending, 2, IPStatus.TimedOut);
            pending = Probe(card);
            Finish(pending, 3, IPStatus.TimedOut);
            pending = Probe(card);
            Finish(pending, 4);
            Assert(history.Select(row => row.Status).SequenceEqual(["Offline", "Alert · loss threshold reached"]),
                "A single success incorrectly announced recovery.");
            pending = Probe(card);
            Finish(pending, 5);
            pending = Probe(card);
            card.SetPaused(true);
            Finish(pending, 6, IPStatus.TimedOut);
            Assert(history.Select(row => row.Status).SequenceEqual(
                ["Offline", "Alert · loss threshold reached", "Online", "Alert · recovered"]),
                "The threshold repeated, recovery was lost, or stale results entered history.");
        }),
        ("status confirmation is consecutive, independent per host and resettable", () =>
        {
            var first = new MonitorHistory();
            var second = new MonitorHistory();
            (StatusEntry? Transition, string? Alert) Record(MonitorHistory history, string host, bool success) =>
                history.Record(host, new PingEvent(DateTime.Now, success, 1), 2);
            Assert(Record(first, "a", false).Transition is null && Record(second, "b", false).Transition is null,
                "Failures on separate hosts combined into an outage.");
            Assert(Record(first, "a", true).Transition is null && Record(first, "a", false).Transition is null,
                "Alternating results were treated as consecutive.");
            Assert(Record(first, "a", false).Transition?.Status == "Offline", "Second failure did not confirm DOWN.");
            Assert(Record(first, "a", true).Transition is null && Record(first, "a", false).Transition is null &&
                Record(first, "a", true).Transition is null && Record(first, "a", true).Transition?.Status == "Online",
                "Recovery did not require consecutive successes.");
            Assert(Record(first, "a", true).Transition is null, "Stable status repeated its notification.");
            first.Reset("a");
            Assert(Record(first, "a", true).Transition is null && Record(first, "a", true).Transition?.Status == "Online",
                "Reset retained confirmation from an earlier session.");
            Assert(Record(first, "new-host", false).Transition is null, "Changing targets retained the old streak.");
        }),
        ("aliases and favorite sets persist without changing probe targets", () =>
        {
            string path = Path.Combine(root, Guid.NewGuid().ToString("N") + ".library.json");
            var library = new MonitorLibrary(path);
            library.Aliases.Add("lab router", "127.0.0.1");
            var saved = new HostDefinition("127.0.0.1", 3, 1200, true);
            library.Favorites.Add(new FavoriteSet("Lab", [saved]));
            library.Save();
            var loaded = new MonitorLibrary(path);
            loaded.Load();
            Assert(loaded.Resolve("LAB ROUTER") == saved.Address &&
                loaded.Favorites.Single().Hosts.Single() == saved, "The monitor library failed to roundtrip.");
            using var card = Card();
            card.ResolveAlias = loaded.Resolve;
            Field<TextBox>(card, "_address").Text = "LAB ROUTER";
            card.StartConfiguredMonitor();
            Assert(ControlledPing.Requests.Single().Target == saved.Address &&
                card.GetFavoriteDefinition().Address == saved.Address, "Alias text was used as a network address.");
            File.WriteAllText(path, "{broken");
            try { loaded.Load(); throw new InvalidOperationException("Malformed library was accepted."); }
            catch (JsonException) { }
            Assert(loaded.Favorites.Single().Hosts.Single() == saved, "Invalid data replaced the existing library.");
        }),
        ("probe logging flushes valid JSON lines without overwriting existing files", () =>
        {
            string path = Path.Combine(root, Guid.NewGuid().ToString("N") + ".jsonl");
            var log = new ProbeLog(path);
            var entry = new ProbeLogEntry(new DateTime(2026, 12, 1), "127.0.0.1", false, null);
            Assert(log.TryWrite(entry), "New log did not accept a sample.");
            log.Stop();
            log.Completion.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            Assert(JsonSerializer.Deserialize<ProbeLogEntry>(File.ReadLines(path).Single()) == entry,
                "Probe log did not flush the accepted sample.");
            try { _ = new ProbeLog(path); throw new InvalidOperationException("Existing log was overwritten."); }
            catch (IOException) { }
        }),
        ("trace arguments are bounded and graphical hop parsing handles timeouts", () =>
        {
            var start = TraceRouteDialog.BuildStartInfo(IPAddress.IPv6Loopback);
            Assert(Path.GetFileName(start.FileName).Equals("tracert.exe", StringComparison.OrdinalIgnoreCase) &&
                !start.UseShellExecute && start.ArgumentList.SequenceEqual(["-d", "-h", "24", "-w", "750", "::1"]),
                "Unexpected executable or trace arguments.");
            Assert(TraceRouteDialog.TryReadHop("  2     *        *        *     Request timed out.", out int timedOut, out bool missed)
                && timedOut == 2 && missed, "Timed-out hop was not recognized.");
            Assert(TraceRouteDialog.TryReadHop("  3    <1 ms    <1 ms    <1 ms  127.0.0.1", out int arrived, out bool failed)
                && arrived == 3 && !failed, "Responding hop was not recognized.");
            Assert(!TraceRouteDialog.TryReadHop("Tracing route over a maximum of 24 hops", out _, out _) &&
                !TraceRouteDialog.TryReadHop(" 25    1 ms", out _, out _), "A non-hop line entered the animation.");
        }),
        ("app settings round-trip, clamp and survive damaged files", () =>
        {
            string path = Path.Combine(root, Guid.NewGuid().ToString("N"), "settings.json");
            Assert(AppSettings.Load(path) == AppSettings.Defaults && AppSettings.Defaults.DefaultIntervalSeconds == 1,
                "A missing settings file did not fall back to the 1-second default.");
            new AppSettings(5, 1200, true).Save(path);
            Assert(AppSettings.Load(path) == new AppSettings(5, 1200, true), "Saved settings did not round-trip.");
            File.WriteAllText(path, "{\"DefaultIntervalSeconds\":999,\"DefaultTimeoutMs\":1}");
            Assert(AppSettings.Load(path) == new AppSettings(60, 100, false), "Out-of-range settings were not clamped.");
            File.WriteAllText(path, "{ not json");
            Assert(AppSettings.Load(path) == AppSettings.Defaults, "A damaged settings file blocked startup defaults.");
            Assert(Directory.GetFiles(Path.GetDirectoryName(path)!, "*.tmp").Length == 0, "Settings staging file was left behind.");
        }),
        ("new monitors start with the configured default interval and theme", () =>
        {
            using var form = new MainForm(new AppSettings(7, 1500, true), settingsPath: null);
            Assert(ReferenceEquals(Field<AppTheme>(form, "_theme"), Themes.ModernDark), "Saved dark theme was not applied at startup.");
            Assert(Cards(form).All(card => Session(card).IntervalSeconds == 7 && Session(card).TimeoutMs == 1500),
                "Startup monitors ignored the default interval and timeout.");
            Call(form, "AddCard", false, null!);
            Assert(Session(Cards(form)[^1]).IntervalSeconds == 7, "A new monitor ignored the default interval.");
            using var plain = new MainForm();
            Assert(Cards(plain).All(card => Session(card).IntervalSeconds == 1), "The default interval is no longer 1 second.");
        }),
        ("visual styles switch live and keep the dashboard intact", () =>
        {
            using var form = new MainForm(new AppSettings(Style: VisualStyle.Classic), settingsPath: null);
            Assert(ReferenceEquals(Field<AppTheme>(form, "_theme"), Themes.Light) && !Field<PingLogPanel>(form, "_pingLog").Visible,
                "Classic did not start with the 3.0 palette and without the ping log.");
            var before = Cards(form).ToArray();
            foreach (var style in new[] { VisualStyle.Modern, VisualStyle.Native, VisualStyle.Classic })
            {
                foreach (bool dark in new[] { false, true })
                {
                    Call(form, "ApplyVisualStyle", style, dark);
                    Assert(ReferenceEquals(Field<AppTheme>(form, "_theme"), Themes.For(style, dark)) &&
                        Cards(form).SequenceEqual(before) &&
                        Cards(form).All(card => Field<VisualStyle>(card, "_style") == style && ReferenceEquals(Field<AppTheme>(card, "_theme"), Themes.For(style, dark))),
                        $"Switching to {style} (dark={dark}) lost cards or left a card behind.");
                    Assert(Field<VisualStyle>(form, "_style") == style, "The dashboard style did not follow the switch.");
                }
            }
            Assert(new AppSettings().Style == VisualStyle.Modern, "Modern is not the default for new installs.");
            using var card = new MonitorCard(Themes.ModernLight, new ControlledPing(), new ControlledScheduler());
            card.SetBounds(0, 0, 360, 320);
            card.SetVisualStyle(VisualStyle.Modern);
            Session(card).Start("127.0.0.1");
            Finish(Probe(card), 0, latency: 12);
            using var bitmap = new Bitmap(card.Width, card.Height);
            card.DrawToBitmap(bitmap, card.ClientRectangle);
            Assert(bitmap.GetPixel(2, 2).ToArgb() == Themes.ModernLight.Background.ToArgb(), "Modern card did not leave the canvas margin around the rounded card.");
        }),
        ("every launch opens at the size that shows two full cards and five log lines", () =>
        {
            using var form = new MainForm();
            Call(form, "OnLoad", EventArgs.Empty);
            Call(form, "LayoutCards");
            float scale = form.DeviceDpi / 96f;
            var work = Screen.FromControl(form).WorkingArea.Size;
            int chromeW = form.Width - form.ClientSize.Width, chromeH = form.Height - form.ClientSize.Height;
            var expected = new Size(
                Math.Min((int)Math.Round(MainForm.StartupWidth * scale), work.Width - chromeW),
                Math.Min((int)Math.Round(MainForm.StartupHeight * scale), work.Height - chromeH));
            Assert(form.ClientSize == expected, $"Startup size was {form.ClientSize}, expected {expected}.");
            if (expected.Height == (int)Math.Round(MainForm.StartupHeight * scale))
            {
                var log = Field<PingLogPanel>(form, "_pingLog");
                Assert(Field<bool>(log, "_present") && log.Expanded && log.Height >= log.ExpandedHeight * scale - 1, "The ping log should be open at the startup size.");
                Assert(log.ExpandedHeight >= 46 + 5 * 17, "The startup ping log should show at least five lines.");
                Assert(Cards(form).All(card => card.Height / scale >= 330), "Startup cards are too short to show every Modern row.");
            }
        }),
        ("the toolbar theme button switches theme in one click and styles from its menu", () =>
        {
            using var form = new MainForm();
            Call(form, "OnLoad", EventArgs.Empty);
            Call(form, "LayoutToolbar");
            var button = Field<PillButton>(form, "_themeButton");
            var bulk = Field<PillButton>(form, "_bulkButton");
            Assert(button.Left > bulk.Right && button.Height == bulk.Height, "The theme button should sit after Start / pause all at the same height.");
            Assert(!Field<AppTheme>(form, "_theme").IsDark, "Startup should be light by default.");
            Call(button, "OnClick", EventArgs.Empty);
            Assert(Field<AppTheme>(form, "_theme").IsDark && Field<AppSettings>(form, "_settings").DarkTheme, "One click should switch to dark and remember it.");
            Assert(button.AccessibleName == "Switch to light theme", "The theme button should describe its next action.");
            Call(form, "ChooseStyle", VisualStyle.Classic);
            Assert(Field<VisualStyle>(form, "_style") == VisualStyle.Classic && Field<AppSettings>(form, "_settings").Style == VisualStyle.Classic
                && Field<AppTheme>(form, "_theme").IsDark, "Choosing a style from the menu should apply it, keep dark and remember it.");
        }),
        ("the Columns icon previews layouts and applies a choice", () =>
        {
            using var form = new MainForm();
            Call(form, "OnLoad", EventArgs.Empty);
            Call(form, "LayoutToolbar");
            var button = Field<PillButton>(form, "_columnsButton");
            Assert(button.Text.Length == 0 && button.AccessibleName == "Columns" && button.Width * 96 / form.DeviceDpi < 60, "Columns should be a small icon button named Columns.");
            Call(form, "ChooseLayout", new LayoutChoice(3, false, "3 columns"));
            Assert(Field<int>(form, "_layoutColumns") == 3 && !Field<bool>(form, "_sideBySide"), "Choosing 3 columns did not apply.");
            Call(form, "ChooseLayout", ColumnsFlyout.Choices[^1]);
            Assert(Field<bool>(form, "_sideBySide"), "Choosing one row did not apply.");
        }),
        ("the ping log starts open and remembers when the user folds it", () =>
        {
            Assert(new AppSettings().PingLogOpen, "The ping log should be open by default.");
            using var form = new MainForm();
            Call(form, "OnLoad", EventArgs.Empty);
            Call(form, "LayoutCards");
            var log = Field<PingLogPanel>(form, "_pingLog");
            Assert(log.Expanded, "The ping log did not start open at the startup window size.");
            log.Toggle();
            Assert(!log.Expanded && !Field<AppSettings>(form, "_settings").PingLogOpen, "Folding the log was not remembered.");
            using var reopened = new MainForm(new AppSettings(PingLogOpen: false), settingsPath: null);
            Assert(!Field<PingLogPanel>(reopened, "_pingLog").Expanded, "A remembered folded log reopened.");
        }),
        ("a popped-out monitor takes its ping log lines with it", () =>
        {
            using var form = new MainForm();
            Call(form, "AddCard", false, null!);
            var cards = Cards(form).ToArray();
            MonitorCard first = cards[0], second = cards[1];
            var main = Field<PingLogPanel>(form, "_pingLog");
            var now = DateTime.Now;
            Call(form, "OnMonitorSample", first, new PingEvent(now, true, 5));
            Call(form, "OnMonitorSample", second, new PingEvent(now, true, 7));
            var popup = Detach(form, first);
            Assert(popup.PingLog is { } log && log.ShownLineCount == 1 && popup.Controls.Contains(log) && main.ShownLineCount == 1,
                "Pop-out did not move the monitor's recent lines into its own log.");
            Call(form, "OnMonitorSample", first, new PingEvent(now, false, 0));
            Call(form, "OnMonitorSample", second, new PingEvent(now, true, 6));
            Assert(popup.PingLog!.ShownLineCount == 2 && main.ShownLineCount == 2,
                "Replies were not routed to the window that shows the monitor.");
            popup.Close();
            Assert(Registry(form).Find(first)!.Window is null && main.ShownLineCount == 4,
                "Docking the monitor back did not return its lines to the main log.");
        }),
        ("invalid monitor targets are flagged inline without a modal dialog", () =>
        {
            RecordedMessageBox.Messages.Clear();
            using var card = new MonitorCard(Themes.Light, new ControlledPing(), new ControlledScheduler());
            Field<TextBox>(card, "_address").Text = "not a host!";
            Call(card, "StartOrPing");
            Assert(Field<bool>(card, "_invalidAddress") && RecordedMessageBox.Messages.Count == 0 &&
                Session(card).Target.Length == 0, "Invalid input was not flagged inline.");
            Field<TextBox>(card, "_address").Text = "127.0.0.1";
            Assert(!Field<bool>(card, "_invalidAddress"), "Editing did not clear the invalid state.");
        })
    ];
}
