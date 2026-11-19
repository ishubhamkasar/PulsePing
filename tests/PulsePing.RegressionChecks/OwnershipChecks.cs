using PulsePingNative;
using System.Text.Json;

namespace PulsePingChecks;
internal static partial class Checks
{
    private static HostRegistry Registry(MainForm form) => Field<HostRegistry>(form, "_hosts");
    private static DetachedMonitorWindow Detach(MainForm form, MonitorCard card)
    {
        Call(form, "PopOutCard", card);
        return Registry(form).Find(card)!.Window!;
    }
    private static HostDefinition[] Export(MainForm form)
    {
        string path = Fixture("unused"); Call(form, "ExportHosts");
        return JsonSerializer.Deserialize<HostDefinition[]>(File.ReadAllText(path))!;
    }
    private static (string, Action)[] Ownership() =>
    [
        ("H01 duplicate targets retain distinct stable identities", () =>
        {
            using var form = new MainForm();
            var definition = new HostDefinition("localhost", 3, 700, true);
            Import(form, JsonSerializer.Serialize(new[] { definition, definition }));
            var hosts = Registry(form).All;
            Assert(hosts[0].Id != hosts[1].Id && Export(form).Length == 2, "Duplicate targets collapsed");
            var popup = Detach(form, hosts[0].Card); popup.Close();
            Assert(Registry(form).All.SequenceEqual(hosts), "Move replaced identity or order");
        }),
        ("H02 repeated registration rejected", () =>
        {
            using var form = new MainForm(); var card = Cards(form)[0];
            bool rejected = false;
            try { form.RegisterCard(card); } catch (InvalidOperationException) { rejected = true; }
            Assert(rejected && Registry(form).All.Length == 2, "Duplicate registration accepted");
        }),
        ("H03 detach and reattach preserve one owner", () =>
        {
            using var form = new MainForm(); var card = Cards(form)[0]; var host = Registry(form).Find(card);
            for (int i = 0; i < 5; i++)
            {
                var popup = Detach(form, card); Call(form, "PopOutCard", card);
                Assert(Registry(form).All.Length == 2 && Cards(form).Count == 1 && popup.Controls.Contains(card), "Detach lost ownership");
                popup.TopMost = true; popup.Close();
                Assert(Cards(form).Count == 2 && ReferenceEquals(Registry(form).Find(card), host) && !card.IsDisposed,
                    "Close duplicated/disposed monitor");
                Assert(popup.IsDisposed && popup.ReturnToDashboard is null && popup.RefreshTitleBar is null, "Window callback retained");
            }
        }),
        ("H04 mixed repeated exports roundtrip settings", () =>
        {
            using var form = new MainForm(); var definitions = Definitions(3);
            Import(form, JsonSerializer.Serialize(definitions)); var cards = Cards(form).ToArray();
            using var first = Detach(form, cards[0]); using var second = Detach(form, cards[2]);
            for (int i = 0; i < 3; i++) Assert(Export(form).SequenceEqual(definitions), "Mixed export changed schema/order/settings");
            first.Close(); second.Close();
            using var again = Detach(form, cards[1]);
            var exported = Export(form);
            using var other = new MainForm(); Import(other, JsonSerializer.Serialize(exported));
            Assert(Export(other).SequenceEqual(definitions), "Roundtrip mismatch");
        }),
        ("H05 all views follow rapid theme changes", () =>
        {
            using var form = new MainForm(); var a = Cards(form)[0]; var b = Cards(form)[1];
            using var popup = Detach(form, a);
            for (int i = 0; i < 10; i++)
            {
                var theme = i % 2 == 0 ? Themes.Dark : Themes.Light; Call(form, "ApplyTheme", theme);
                Assert(ReferenceEquals(Field<AppTheme>(a, "_theme"), theme) && ReferenceEquals(Field<AppTheme>(b, "_theme"), theme)
                    && popup.BackColor == theme.Background, "Theme diverged");
            }
        }),
        ("H06 new popout and reattached view inherit current theme", () =>
        {
            using var form = new MainForm(); Call(form, "ApplyTheme", Themes.Dark); var card = Cards(form)[0];
            var popup = Detach(form, card); Assert(popup.BackColor == Themes.Dark.Background, "New popup theme wrong");
            popup.Close(); Call(form, "ApplyTheme", Themes.Light);
            Assert(ReferenceEquals(Field<AppTheme>(card, "_theme"), Themes.Light) && popup.ReturnToDashboard is null,
                "Reattached theme/callback wrong");
        }),
        ("H07 detached remove disposes exactly one host", () =>
        {
            using var form = new MainForm(); Call(form, "AddCard", false, null!);
            var card = Cards(form)[0]; var popup = Detach(form, card);
            Call(form, "RemoveCard", card); Call(form, "RemoveCard", card);
            Assert(card.IsDisposed && popup.IsDisposed && popup.ReturnToDashboard is null && Registry(form).All.Length == 2,
                "Removal leaked/resurrected host");
            Call(form, "ApplyTheme", Themes.Dark);
        }),
        ("H08 minimum-two removal clears independent of docking", () =>
        {
            using var form = new MainForm(); Import(form, JsonSerializer.Serialize(Definitions(2)));
            var card = Cards(form)[0]; using var popup = Detach(form, card); var id = Registry(form).Find(card)!.Id;
            Call(form, "RemoveCard", card);
            Assert(!card.IsDisposed && card.Address == "" && Registry(form).Find(card)!.Id == id && Registry(form).All.Length == 2,
                "Minimum-two clear lost identity");
        }),
        ("H09 shutdown disposes all windows and sessions", () =>
        {
            var form = new MainForm(); var card = Card(); form.RegisterCard(card); var pending = Probe(card);
            var popup = Detach(form, card); var cards = Registry(form).All.Select(h => h.Card).ToArray();
            form.Dispose(); form.Dispose(); Finish(pending, 0);
            Assert(Registry(form).All.Length == 0 && cards.All(c => c.IsDisposed) && popup.IsDisposed &&
                popup.ReturnToDashboard is null && Session(card).Statistics.Attempts == 0, "Shutdown leaked ownership/result");
        }),
        ("H10 moving views preserves in-flight generation and statistics", () =>
        {
            using var form = new MainForm(); var card = Card(); form.RegisterCard(card);
            Finish(Probe(card), 0, latency: 11); var pending = Probe(card); var session = Session(card);
            var popup = Detach(form, card); popup.Close(); Finish(pending, 1, latency: 22);
            Assert(ReferenceEquals(session, Session(card)) && session.Statistics.History.SequenceEqual(new long?[] {11, 22}) &&
                !ControlledPing.Requests[1].Token.IsCancellationRequested, "Moving view restarted session");
        }),
        ("H11 pause while detached still rejects late completion", () =>
        {
            using var form = new MainForm(); var card = Card(); form.RegisterCard(card); var pending = Probe(card);
            using var popup = Detach(form, card); card.SetPaused(true); popup.Close(); Finish(pending, 0);
            Assert(Session(card).Status == "Paused" && Session(card).Statistics.Attempts == 0, "Detached pause safety regressed");
        }),
        ("H12 direct card disposal unregisters popup and callbacks", () =>
        {
            using var form = new MainForm(); var card = Cards(form)[0]; var popup = Detach(form, card);
            card.Dispose();
            Assert(Registry(form).Find(card) is null && popup.IsDisposed && popup.ReturnToDashboard is null, "Disposed card remains owned");
            Call(form, "ApplyTheme", Themes.Dark);
        }),
        ("H13 direct popup disposal reattaches live card", () =>
        {
            using var form = new MainForm(); var card = Cards(form)[0]; var popup = Detach(form, card); popup.Dispose();
            Assert(!card.IsDisposed && Cards(form).Contains(card) && Registry(form).All.Length == 2, "Direct disposal lost host");
        }),
        ("H14 successful import replaces detached ownership", () =>
        {
            using var form = new MainForm(); var old = Cards(form)[0]; var popup = Detach(form, old);
            var expected = Definitions(3); Import(form, JsonSerializer.Serialize(expected));
            Assert(old.IsDisposed && popup.IsDisposed && Export(form).SequenceEqual(expected), "Import left old detached host");
        }),
        ("H15 cancelled popup close preserves detachment", () =>
        {
            using var form = new MainForm(); var card = Cards(form)[0]; using var popup = Detach(form, card);
            popup.FormClosing += (_, e) => e.Cancel = true;
            var args = new FormClosingEventArgs(CloseReason.UserClosing, false);
            typeof(DetachedMonitorWindow).GetMethod("OnFormClosing", Private)!.Invoke(popup, [args]);
            Assert(args.Cancel && ReferenceEquals(Registry(form).Find(card)!.Window, popup), "Cancelled close reattached");
        }),
        ("H16 all-detached windows reattach in stable order", () =>
        {
            using var form = new MainForm(); var original = Cards(form).ToArray();
            var first = Detach(form, original[0]); var second = Detach(form, original[1]);
            Assert(Cards(form).Count == 0 && Registry(form).All.Length == 2, "All-detached ownership lost");
            second.Close(); first.Close();
            Assert(Cards(form).SequenceEqual(original), "Reverse close changed registry order");
        }),
        ("H17 export preserves active and paused duplicate settings", () =>
        {
            using var form = new MainForm(); var active = Card(); var paused = Card();
            form.RegisterCard(active); form.RegisterCard(paused); paused.SetPaused(true);
            Session(active).Configure(2, 800); Session(paused).Configure(4, 1200);
            using var popup = Detach(form, active); var definitions = Export(form);
            Assert(definitions.SequenceEqual(new[] {new HostDefinition("127.0.0.1", 2, 800, false),
                new HostDefinition("127.0.0.1", 4, 1200, true)}), "Active/paused settings or duplicate target lost");
        }),
        ("H18 invalid JSON leaves detached ownership intact", () =>
        {
            using var form = new MainForm(); var card = Cards(form)[0]; using var popup = Detach(form, card);
            Import(form, "{invalid");
            Assert(Registry(form).All.Length == 2 && ReferenceEquals(Registry(form).Find(card)!.Window, popup)
                && !card.IsDisposed && RecordedMessageBox.Messages.Count == 1, "Invalid import destroyed detached host");
        }),
        ("H19 foreign-thread view mutation is rejected", () =>
        {
            using var form = new MainForm(); var card = Cards(form)[0];
            var error = Task.Run(() => { try { Call(form, "PopOutCard", card); return (Exception?)null; }
                catch (Exception ex) { return ex.GetBaseException(); } }).Result;
            Assert(error is InvalidOperationException && Cards(form).Count == 2 && Registry(form).Find(card)!.Window is null,
                "Cross-thread detach mutated ownership");
        }),
        ("H20 detached remove rejects pending response", () =>
        {
            using var form = new MainForm(); var card = Card(); form.RegisterCard(card); var pending = Probe(card);
            var popup = Detach(form, card); Call(form, "RemoveCard", card); Finish(pending, 0);
            Assert(card.IsDisposed && popup.IsDisposed && Session(card).Statistics.Attempts == 0 &&
                Registry(form).Find(card) is null, "Removed session accepted late reply");
        })
    ];
}
