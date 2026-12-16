using System.Net.NetworkInformation;
using System.Reflection;
using System.Text.Json;
using PulsePingNative;

namespace PulsePingChecks;

internal static partial class Checks
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static string root = "";
    private static readonly ControlledUiContext Ui = new();
    private static T Field<T>(object item, string name) => (T)(item.GetType().GetField(name, Private)?.GetValue(item)
        ?? item.GetType().GetProperty(name, Private)?.GetValue(item)
        ?? throw new MissingFieldException(item.GetType().Name, name));
    private static void Set(object item, string name, object value) => (item.GetType().GetField(name, Private)
        ?? throw new MissingFieldException(item.GetType().Name, name)).SetValue(item, value);
    private static object? Call(object item, string name, params object[] args) => (item.GetType().GetMethod(name, Private)
        ?? throw new MissingMethodException(item.GetType().Name, name)).Invoke(item, args);
    private static void Assert(bool value, string evidence)
    {
        if (!value) throw new InvalidOperationException(evidence);
    }
    private static Task Probe(MonitorCard card) => (Task)Call(card, "ProbeAsync")!;
    private static MonitorSession Session(MonitorCard card) => Field<MonitorSession>(card, "_session");
    private static MonitorCard Card()
    {
        var card = new MonitorCard(Themes.Light, new ControlledPing(), new ControlledScheduler());
        Session(card).Start("127.0.0.1");
        return card;
    }
    private static void Finish(Task task, int request, IPStatus status = IPStatus.Success, long latency = 123)
    {
        ControlledPing.Requests[request].Completion.SetResult(new(status == IPStatus.Success, latency));
        Drain(task);
    }
    private static void Drain(Task task)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (!task.IsCompleted && clock.Elapsed < TimeSpan.FromSeconds(3))
        {
            Ui.Pump();
            Thread.Sleep(1);
        }
        Assert(task.IsCompleted, "Controlled continuation did not finish within 3 seconds");
        task.GetAwaiter().GetResult();
    }
    private static List<MonitorCard> Cards(MainForm form) => Field<List<MonitorCard>>(form, "_cards");
    private static string Fixture(string json)
    {
        string path = Path.Combine(root, Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(path, json);
        ControlledFileDialog.SelectedPath = path;
        return path;
    }
    private static void Import(MainForm form, string json)
    {
        Fixture(json);
        Call(form, "ImportHosts");
    }
    private static HostDefinition[] Definitions(int count) => Enumerable.Range(1, count)
        .Select(i => new HostDefinition($"host-{i}.invalid", 60, 100, true)).ToArray();

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length > 1 || (args.Length == 1 && args[0] != "--known-defects"))
        {
            Console.Error.WriteLine("Usage: dotnet run --project tests/PulsePing.RegressionChecks/Checks.csproj -- [--known-defects]");
            return 2;
        }
        bool defects = args.Length == 1;
        ApplicationConfiguration.Initialize();
        WindowsFormsSynchronizationContext.AutoInstall = false;
        SynchronizationContext.SetSynchronizationContext(Ui);
        root = Path.Combine(Path.GetTempPath(), "PulsePing-regressions-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        (string Name, Action Body)[] cases = defects ? Defects() : [.. Baseline(), .. Defects().Take(5), .. Lifecycle(), .. Ownership(), .. MonitorToolChecks()];
        Console.WriteLine(defects
            ? "KNOWN DEFECTS: assertions describe repaired behavior; failures remain failures (exit 1)."
            : "BASELINE + WS02 + WS03: characterization and repaired lifecycle regression checks.");
        int failed = 0;
        foreach (var test in cases)
        {
            ControlledPing.Requests.Clear();
            RecordedMessageBox.Messages.Clear();
            ControlledFileDialog.Result = DialogResult.OK;
            try { test.Body(); Console.WriteLine($"PASS {test.Name}"); }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine($"FAIL {test.Name}: {ex.GetBaseException().Message}");
            }
            finally
            {
                foreach (var form in HeadlessForm.Instances.ToArray()) form.Dispose();
                HeadlessForm.Instances.Clear();
            }
        }
        Console.WriteLine($"TOTAL {cases.Length}; PASS {cases.Length - failed}; FAIL {failed}; SKIP 0");
        Console.WriteLine("Local fixture evidence retained: " + root);
        return failed == 0 ? 0 : 1;
    }

    private static (string, Action)[] Baseline() =>
    [
        ("B01 paused monitor sends no request", () =>
        {
            using var card = Card(); card.SetPaused(true);
            Assert(Probe(card).IsCompleted && ControlledPing.Requests.Count == 0, "Paused probe sent a request");
        }),
        ("B02 overlapping probes are serialized", () =>
        {
            using var card = Card(); var first = Probe(card); var second = Probe(card);
            Assert(second.IsCompleted && ControlledPing.Requests.Count == 1, "More than one in-flight request");
            Finish(first, 0);
            Assert(Session(card).Statistics.Attempts == 1, "Duplicate completion counted");
        }),
        ("B03 independent hosts may complete out of order", () =>
        {
            using var a = Card(); using var b = Card(); Session(b).Start("::1");
            var first = Probe(a); var second = Probe(b);
            Finish(second, 1, latency: 20); Finish(first, 0, latency: 10);
            Assert(Field<IReadOnlyList<long?>>(a, "_history").SequenceEqual(new long?[] { 10 }) &&
                Field<IReadOnlyList<long?>>(b, "_history").SequenceEqual(new long?[] { 20 }), "Cross-host contamination");
        }),
        ("B04 success/failure statistics", () =>
        {
            using var card = Card();
            Finish(Probe(card), 0, latency: 10);
            Finish(Probe(card), 1, IPStatus.TimedOut, 0);
            Finish(Probe(card), 2, latency: 30);
            Assert(Session(card).Statistics.Attempts == 3 && Session(card).Statistics.Failures == 1 &&
                Field<IReadOnlyList<long?>>(card, "_history").SequenceEqual(new long?[] { 10, null, 30 }), "Expected 3 attempts, 1 failure and [10,null,30]");
        }),
        ("B05 quiescent clear resets statistics", () =>
        {
            using var card = Card(); Finish(Probe(card), 0); card.ClearMonitor();
            Assert(card.Address == "" && Session(card).Statistics.Attempts == 0 &&
                Field<IReadOnlyList<long?>>(card, "_history").Count == 0, "Clear retained state");
        }),
        ("B06 disposed monitor ignores completion", () =>
        {
            using var card = Card(); var task = Probe(card); card.Dispose(); Finish(task, 0);
            Assert(Session(card).Statistics.Attempts == 0, "Disposed card counted a result");
        }),
        ("B07 docked host export/import roundtrip", () =>
        {
            using var form = new MainForm(); var expected = Definitions(2);
            Import(form, JsonSerializer.Serialize(expected));
            string path = Fixture("unused"); Call(form, "ExportHosts");
            var actual = JsonSerializer.Deserialize<HostDefinition[]>(File.ReadAllText(path))!;
            Assert(actual.SequenceEqual(expected), "Export differs from imported paused definitions");
            Assert(ControlledPing.Requests.Count == 0, "Paused import initiated monitoring");
        }),
        ("B08 docked themes propagate", () =>
        {
            using var form = new MainForm(); Call(form, "ApplyTheme", Themes.Dark);
            Assert(Cards(form).All(c => ReferenceEquals(Field<AppTheme>(c, "_theme"), Themes.Dark)), "Docked theme mismatch");
        }),
        ("B09 malformed JSON preserves session", () => InvalidImport("{not-json")),
        ("B10 empty host list preserves session", () => InvalidImport("[]")),
        ("B11 null document preserves session", () => InvalidImport("null")),
        ("oversized valid JSON preserves session", () =>
            InvalidImport(JsonSerializer.Serialize(Definitions(1)) + new string(' ', 1024 * 1024))),
        ("legacy UTF-16 BOM host file preserves timing and address types", () =>
        {
            using var form = new MainForm();
            HostDefinition[] expected =
            [
                new("localhost", 3, 800, true),
                new("127.0.0.1", 7, 1200, true),
                new("::1", 11, 1500, true)
            ];
            string json = JsonSerializer.Serialize(expected);
            string path = Fixture("");
            File.WriteAllText(path, json, System.Text.Encoding.Unicode);
            Call(form, "ImportHosts");
            Assert(Export(form).SequenceEqual(expected) && RecordedMessageBox.Messages.Count == 0,
                "Legacy host file failed to roundtrip with its original settings.");
        }),
        ("wrong JSON field type preserves session", () =>
            InvalidImport("[{\"Address\":\"localhost\",\"IntervalSeconds\":\"1\",\"TimeoutMs\":900}]")),
        ("unwritable export preserves prior file and reports error", () =>
        {
            using var form = new MainForm();
            const string original = "previous export";
            string path = Fixture(original);
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                Call(form, "ExportHosts");
            Assert(File.ReadAllText(path) == original && RecordedMessageBox.Messages.Count == 1,
                "The previous file must survive a failed export and the user must see an error.");
        }),
        ("B14 invalid address preserves session", () => InvalidImport("[{\"Address\":\"not a host\",\"IntervalSeconds\":1,\"TimeoutMs\":900}]")),
        ("B15 invalid timing preserves session", () => InvalidImport("[{\"Address\":\"localhost\",\"IntervalSeconds\":0,\"TimeoutMs\":900}]")),
        ("B16 mixed valid and invalid import preserves session", () => InvalidImport("[{\"Address\":\"localhost\",\"IntervalSeconds\":1,\"TimeoutMs\":900},null]")),
        ("B12 import at supported limit", () =>
        {
            using var form = new MainForm(); Import(form, JsonSerializer.Serialize(Definitions(64)));
            Assert(Cards(form).Count == 64 && RecordedMessageBox.Messages.Count == 0 && ControlledPing.Requests.Count == 0,
                "64 paused entries were not accepted intact");
        }),
        ("B13 host timing values are clamped", () =>
        {
            using var card = Card(); card.LoadDefinition(new("127.0.0.1", 0, 99999, true));
            Assert(card.GetDefinition() == new HostDefinition("127.0.0.1", 1, 5000, true), "Timing clamp changed");
        }),
        ("compact dashboard reflows inside the original window bounds", () =>
        {
            using var form = new MainForm();
            Call(form, "OnLoad", EventArgs.Empty);
            Call(form, "LayoutToolbar");
            Call(form, "LayoutCards");
            var bounds = form.Bounds;
            var board = Field<Panel>(form, "_board");
            var initialCards = Cards(form);
            Assert(initialCards.All(card => Field<bool>(card, "ShowResponseTimestamps")),
                "Wide monitor panels should show response timestamps.");
            Assert(form.ClientSize.Width > form.ClientSize.Height &&
                initialCards.All(card => card.Width * 96 / form.DeviceDpi >= 300),
                "The startup window should be landscape with two full-width monitor panes.");
            foreach (var card in initialCards)
            {
                var footer = ((Rectangle Address, Rectangle Ping, Rectangle Pause))Call(card, "FooterBounds")!;
                var input = Field<TextBox>(card, "_address");
                var ping = Field<Button>(card, "_pingButton");
                Assert(footer.Address.Left == Field<int>(card, "LogicalWidth") - footer.Ping.Right &&
                    footer.Ping.Left > footer.Address.Right &&
                    Math.Abs((2 * input.Top + input.Height) - (2 * ping.Top + ping.Height)) <= 3,
                    "The address field and Ping button should share a centerline and consistent spacing.");
            }
            Assert(initialCards[0].Location == Point.Empty &&
                initialCards[1].Right == board.ClientSize.Width &&
                initialCards[1].Bottom == board.ClientSize.Height &&
                initialCards[1].Left - initialCards[0].Right is >= 1 and <= 2,
                "The dashboard must meet the viewport edges with only a thin interior divider.");
            using (Detach(form, initialCards[1]))
                Assert(initialCards[0].Bounds == board.ClientRectangle,
                    "A single docked monitor must fill the dashboard.");
            var first = Cards(form)[0];
            int initialHeight = first.Height;
            Call(form, "AddCard", false, null!);
            var cards = Cards(form);
            Assert(form.Bounds == bounds && cards.Count == 3 && cards[2].Top > first.Top &&
                first.Height < initialHeight, $"Window {bounds} -> {form.Bounds}, first {initialHeight} -> {first.Bounds}, third {cards[2].Bounds}.");
            Call(form, "AddCard", false, null!);
            Assert(form.Bounds == bounds && Cards(form).Count == 4 &&
                Cards(form).All(card => board.ClientRectangle.Contains(card.Bounds)) &&
                board.AutoScrollMinSize.Height == board.ClientSize.Height,
                "Four monitors should fit in the landscape dashboard without scrolling.");
            Call(form, "UseSideBySide");
            var sideBySide = Cards(form);
            Assert(form.Bounds == bounds && sideBySide.All(card => card.Top == 0) &&
                sideBySide.Zip(sideBySide.Skip(1)).All(pair => pair.First.Right < pair.Second.Left) &&
                sideBySide.Max(card => card.Width) - sideBySide.Min(card => card.Width) <= 1 &&
                sideBySide[^1].Right == board.ClientSize.Width && board.AutoScrollMinSize == Size.Empty,
                "Side-by-side mode should divide the viewport equally without scrolling.");
            form.Width = form.MinimumSize.Width;
            Call(form, "LayoutCards");
            Assert(sideBySide.All(card => board.ClientRectangle.Contains(card.Bounds) &&
                card.ClientRectangle.Contains(Field<TextBox>(card, "_address").Bounds) &&
                card.ClientRectangle.Contains(Field<Button>(card, "_pingButton").Bounds)),
                "Four equal columns and their controls should fit at minimum width.");
            form.Bounds = bounds;
            Call(form, "SetLayoutColumns", 2);
            form.Height = form.MinimumSize.Height;
            Call(form, "LayoutCards");
            Assert(Cards(form).All(card => board.ClientRectangle.Contains(card.Bounds)) &&
                board.AutoScrollMinSize.Height == board.ClientSize.Height,
                $"Four monitors should fit at minimum height. Viewport={board.ClientSize}, scroll area={board.AutoScrollMinSize}.");
            foreach (var card in Cards(form))
            {
                var input = Field<TextBox>(card, "_address");
                var ping = Field<Button>(card, "_pingButton");
                Assert(card.ClientRectangle.Contains(input.Bounds) && card.ClientRectangle.Contains(ping.Bounds) &&
                    input.Right < ping.Left && input.Font.Size < 11f && ping.Font.Size < 9.5f,
                    "Compact host controls must fit inside each pane.");
            }
            form.Bounds = bounds;
            Call(form, "SetLayoutColumns", 1);
            Assert(form.Bounds == bounds && cards.All(card => card.Left == first.Left),
                "Choosing one column changed the window or left multiple columns.");
            Import(form, JsonSerializer.Serialize(Definitions(64)));
            Assert(form.Bounds == bounds && Cards(form).Count == 64 &&
                board.AutoScrollMinSize.Height > board.ClientSize.Height,
                "Large imports must scroll inside the current window.");
            Call(form, "UseSideBySide");
            var dense = Cards(form);
            Assert(!board.AutoScroll && dense.Count == 64 &&
                dense.All(card => card.Width > 0 && board.ClientRectangle.Contains(card.Bounds)) &&
                dense[^1].Right == board.ClientSize.Width && dense.Max(card => card.Width) - dense.Min(card => card.Width) <= 1,
                $"Expected 64 equal columns without scrollbars. AutoScroll={board.AutoScroll}; viewport={board.ClientRectangle}; first={dense[0].Bounds}; last={dense[^1].Bounds}; widths={dense.Min(card => card.Width)}–{dense.Max(card => card.Width)}.");
            Assert(dense.All(card => !Field<bool>(card, "ShowResponseTimestamps")),
                "Narrow columns must leave room for ping results by hiding timestamps.");
        }),
        ("bulk monitoring pauses and resumes detached monitors without starting blanks", () =>
        {
            using var form = new MainForm();
            var blank = Cards(form)[0];
            var active = Card();
            Field<TextBox>(active, "_address").Text = "127.0.0.1";
            form.RegisterCard(active);
            using var popup = Detach(form, active);
            Call(form, "ToggleAllMonitors");
            Assert(Session(active).Paused && Session(blank).Target.Length == 0,
                "Bulk pause missed a detached monitor or changed an empty slot.");
            Call(form, "ToggleAllMonitors");
            Assert(!Session(active).Paused && ControlledPing.Requests.Count == 1 &&
                Session(blank).Target.Length == 0, "Bulk start did not resume only the configured monitor.");
        })
    ];

    private static void InvalidImport(string json)
    {
        using var form = new MainForm();
        Import(form, JsonSerializer.Serialize(Definitions(2)));
        var before = Cards(form).ToArray();
        Import(form, json);
        Assert(Cards(form).SequenceEqual(before) && RecordedMessageBox.Messages.Count == 1,
            $"Expected original {before.Length} cards and one error; actual cards={Cards(form).Count}, " +
            $"originalsRetained={Cards(form).SequenceEqual(before)}, errors={RecordedMessageBox.Messages.Count}");
    }

    private static (string, Action)[] Defects() =>
    [
        ("D01 completion after pause must be ignored", () => Late("pause")),
        ("D02 completion after clear must be ignored", () => Late("clear")),
        ("D03 old target completion must not enter new session", () => Late("replace")),
        ("D04 detached hosts must remain exportable", () =>
        {
            using var form = new MainForm(); Import(form, JsonSerializer.Serialize(Definitions(2)));
            Call(form, "PopOutCard", Cards(form)[0]);
            string path = Fixture("unused"); Call(form, "ExportHosts");
            int count = JsonSerializer.Deserialize<HostDefinition[]>(File.ReadAllText(path))!.Length;
            Assert(count == 2, $"Export expected 2 hosts; actual {count}");
        }),
        ("D05 detached hosts must receive theme changes", () =>
        {
            using var form = new MainForm(); var card = Cards(form)[0];
            Call(form, "PopOutCard", card); Call(form, "ApplyTheme", Themes.Dark);
            Assert(ReferenceEquals(Field<AppTheme>(card, "_theme"), Themes.Dark), "Detached card retained Light after Dark applied");
        }),
        ("D06 excess imports must not silently truncate", () =>
        {
            using var form = new MainForm(); var before = Cards(form).ToArray();
            Import(form, JsonSerializer.Serialize(Definitions(65)));
            Assert(Cards(form).Count == 65 || (RecordedMessageBox.Messages.Count > 0 && Cards(form).SequenceEqual(before)),
                $"Input=65; imported={Cards(form).Count}; warnings={RecordedMessageBox.Messages.Count}");
        }),
        ("D07 invalid host entry must preserve the existing session", () => InvalidImport("[null]")),
        ("D08 large dashboard must expose all accepted hosts", () =>
        {
            using var form = new MainForm(); Import(form, JsonSerializer.Serialize(Definitions(64)));
            form.ClientSize = new System.Drawing.Size(1180, 600); Call(form, "LayoutCards");
            var board = Field<Panel>(form, "_board");
            int clipped = board.Controls.Cast<Control>().Count(c => !board.ClientRectangle.Contains(c.Bounds));
            Assert(clipped == 0 || board.AutoScroll, $"Cards=64; clipped={clipped}; AutoScroll={board.AutoScroll}");
        })
    ];

    private static void Late(string action)
    {
        using var card = Card(); var pending = Probe(card);
        if (action == "pause") card.SetPaused(true);
        else if (action == "clear") card.ClearMonitor();
        else
        {
            Field<TextBox>(card, "_address").Text = "::1";
            Call(card, "StartOrPing");
            // Prevent real timer ticks from influencing this controlled completion.
            // ControlledScheduler advances only when explicitly fired.
        }
        Finish(pending, 0);
        string status = Field<string>(card, "_status");
        long attempts = Session(card).Statistics.Attempts;
        var history = Field<IReadOnlyList<long?>>(card, "_history");
        Assert(attempts == 0 && history.Count == 0 && status != "Online",
            $"After {action}: target='{card.Address}', status={status}, attempts={attempts}, history=[{string.Join(',', history)}]");
    }
}
