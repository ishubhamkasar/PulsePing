using PulsePingNative;
using System.Net.NetworkInformation;
using System.Text.Json;

namespace PulsePingChecks;

internal static partial class Checks
{
    private static string Snapshot(MonitorSession session) => JsonSerializer.Serialize(new
    {
        session.Target, session.Status, session.Paused, session.Statistics.Attempts,
        session.Statistics.Failures, session.Statistics.AverageLatency, session.Statistics.LossPercent,
        session.Statistics.Events, session.Statistics.History
    });

    private static (string, Action)[] Lifecycle() =>
    [
        ("L01 same-target restart rejects old generation", () =>
        {
            using var card = Card(); var old = Probe(card);
            Session(card).Start("127.0.0.1"); var current = Probe(card);
            Finish(current, 1, latency: 10); string expected = Snapshot(Session(card));
            Finish(old, 0, latency: 999);
            Assert(Snapshot(Session(card)) == expected && ControlledPing.Requests[0].Token.IsCancellationRequested,
                "Restart accepted old sample or did not request cancellation");
        }),
        ("L02 stale finally cannot release newer request", () =>
        {
            using var card = Card(); var old = Probe(card); Session(card).Start("::1"); var current = Probe(card);
            Finish(old, 0); Drain(Probe(card));
            Assert(ControlledPing.Requests.Count == 2, "Old completion unlocked current generation");
            Finish(current, 1, latency: 22);
            Assert(Session(card).Statistics.History.SequenceEqual(new long?[] { 22 }), "Wrong result counted");
        }),
        ("L03 timeout before pause counts exactly once", () =>
        {
            using var card = Card(); var task = Probe(card); Finish(task, 0, IPStatus.TimedOut);
            card.SetPaused(true); string expected = Snapshot(Session(card)); Drain(task);
            Assert(Session(card).Statistics.Attempts == 1 && Session(card).Statistics.Failures == 1 &&
                Session(card).Statistics.LossPercent == 100 && Snapshot(Session(card)) == expected,
                "Accepted timeout was lost or double counted");
        }),
        ("L04 timeout after pause does not count", () =>
        {
            using var card = Card(); var task = Probe(card); card.SetPaused(true);
            string expected = Snapshot(Session(card)); Finish(task, 0, IPStatus.TimedOut);
            Assert(Snapshot(Session(card)) == expected, "Late timeout mutated paused statistics");
        }),
        ("L05 cancelled invalidated request leaves new session intact", () =>
        {
            using var card = Card(); var task = Probe(card); Session(card).Start("::1");
            string expected = Snapshot(Session(card));
            ControlledPing.Requests[0].Completion.SetCanceled(); Drain(task);
            Assert(Snapshot(Session(card)) == expected, "Cancellation contaminated new session");
        }),
        ("L06 live cancellation is not packet loss and permits retry", () =>
        {
            using var card = Card(); var task = Probe(card);
            ControlledPing.Requests[0].Completion.SetCanceled(); Drain(task);
            Assert(Session(card).Statistics.Attempts == 0, "Cancellation counted as loss");
            Finish(Probe(card), 1); Assert(Session(card).Statistics.Attempts == 1, "Retry remained blocked");
            var pending = Probe(card);
            Assert(Session(card).Status == "Online", "A pending probe replaced the last known status.");
            Finish(pending, 2, IPStatus.TimedOut);
            pending = Probe(card);
            Assert(Session(card).Status == "Offline", "Retry hid the previous timeout.");
            Finish(pending, 3);
        }),
        ("L07 repeated pause/resume preserves completed history", () =>
        {
            using var card = Card(); Finish(Probe(card), 0, latency: 17);
            for (int i = 0; i < 3; i++)
            {
                Session(card).Pause(); Session(card).Pause();
                Session(card).Resume(); var task = Probe(card); Session(card).Resume();
                Drain(Probe(card));
                Session(card).Pause(); Finish(task, i + 1);
            }
            Assert(Session(card).Statistics.History.SequenceEqual(new long?[] { 17 }) &&
                ControlledPing.Requests.Count == 4 && Session(card).Status == "Paused", "Repeated lifecycle corrupted session");
        }),
        ("L08 explicit new statistics session resets same target", () =>
        {
            using var card = Card(); Finish(Probe(card), 0); var old = Probe(card);
            Session(card).Start("127.0.0.1", newStatisticsSession: true); Finish(old, 1);
            Assert(Session(card).Statistics.Attempts == 0 && Session(card).Statistics.Events.Count == 0,
                "New statistics session retained previous data");
        }),
        ("L09 scheduler cadence overlap and settings", () =>
        {
            var scheduler = new ControlledScheduler();
            using var session = new MonitorSession(new ControlledPing(), scheduler);
            session.Configure(2, 1500); session.Start("127.0.0.1");
            var task = session.ProbeAsync(); scheduler.Fire(); scheduler.Fire();
            Assert(scheduler.IntervalMs == 2000 && ControlledPing.Requests.Count == 1 &&
                ControlledPing.Requests[0].Timeout == 1500, "Cadence, timeout or overlap mismatch");
            session.Pause(); scheduler.Fire(); session.Dispose(); scheduler.Fire();
            Assert(scheduler.Disposed && !scheduler.Running && ControlledPing.Requests.Count == 1,
                "Stopped/disposed scheduler sent traffic");
            Finish(task, 0);
        }),
        ("L10 transport exception counts one failure", () =>
        {
            using var card = Card(); var task = Probe(card);
            ControlledPing.Requests[0].Completion.SetException(new IOException("synthetic network error")); Drain(task);
            Assert(Session(card).Status == "Offline" && Session(card).Statistics.Attempts == 1 &&
                Session(card).Statistics.Failures == 1, "Transport error not recorded once");
        }),
        ("L11 worker reply is processed on owning UI thread", () =>
        {
            using var card = Card(); int owner = Environment.CurrentManagedThreadId; int notified = 0;
            Session(card).Changed += accepted => { if (accepted) notified = Environment.CurrentManagedThreadId; };
            var task = Probe(card);
            Task.Run(() => ControlledPing.Requests[0].Completion.SetResult(new(true, 5))).GetAwaiter().GetResult();
            Drain(task);
            Assert(notified == owner, $"Expected thread {owner}, actual {notified}");
        }),
        ("L12 queued worker completion is revalidated after UI pause", () =>
        {
            using var card = Card(); var task = Probe(card);
            Task.Run(() => ControlledPing.Requests[0].Completion.SetResult(new(true, 5))).GetAwaiter().GetResult();
            // Do not pump UI messages until AFTER lifecycle invalidation.
            card.SetPaused(true); string expected = Snapshot(Session(card)); Drain(task);
            Assert(Snapshot(Session(card)) == expected, "Validity was checked before UI dispatch");
        }),
        ("L13 foreign-thread lifecycle mutation is rejected", () =>
        {
            using var card = Card(); string expected = Snapshot(Session(card));
            var exception = Task.Run(() => { try { Session(card).Pause(); return (Exception?)null; } catch (Exception ex) { return ex; } }).Result;
            Assert(exception is InvalidOperationException && Snapshot(Session(card)) == expected, "Cross-thread mutation allowed");
        }),
        ("L14 disposed card rejects late failure", () =>
        {
            using var card = Card(); var task = Probe(card); int notifications = 0;
            Session(card).Changed += _ => notifications++;
            card.SampleAccepted += (_, _) => notifications++;
            card.Dispose(); ControlledPing.Requests[0].Completion.SetException(new IOException("late error")); Drain(task);
            Assert(notifications == 0 && Session(card).Statistics.Attempts == 0, "Disposed card was notified");
        }),
        ("L15 bounded histories and averages retain original semantics", () =>
        {
            var scheduler = new ControlledScheduler(); DateTime time = new(2026, 1, 1);
            using var session = new MonitorSession(new ControlledPing(), scheduler, () => time);
            session.Start("127.0.0.1");
            for (int i = 0; i < 65; i++)
            {
                time = time.AddSeconds(1);
                Finish(session.ProbeAsync(), i, i == 64 ? IPStatus.TimedOut : IPStatus.Success, i);
            }
            Assert(session.Statistics.Attempts == 65 && session.Statistics.Failures == 1 &&
                session.Statistics.History.Count == 60 && session.Statistics.Events.Count == 50 &&
                session.Statistics.AverageLatency == 34 && session.Statistics.Events[^1].Time == time &&
                Math.Abs(session.Statistics.LossPercent - 100d / 65) < 0.000001, "Statistics formula/bounds/timestamps changed");
        }),
        ("L16 target replacement resets all state before response", () =>
        {
            using var card = Card(); Finish(Probe(card), 0, IPStatus.TimedOut);
            Session(card).Start("::1");
            Assert(Session(card).Statistics.Attempts == 0 && Session(card).Statistics.Failures == 0 &&
                Session(card).Statistics.AverageLatency is null && Session(card).Statistics.LossPercent == 0 &&
                Session(card).Status == "Waiting", "Replacement retained statistics");
        }),
        ("L17 stale response does not notify the monitor card", () =>
        {
            using var card = Card();
            var animation = Field<System.Windows.Forms.Timer>(card, "_responseAnimationTimer");
            Assert(!animation.Enabled, "An idle card should not run the response animation timer.");
            Finish(Probe(card), 0);
            Assert(animation.Enabled, "An accepted ping should start the response animation.");
            animation.Stop();
            var task = Probe(card);
            card.SetPaused(true);
            int accepted = 0;
            card.SampleAccepted += (_, _) => accepted++;
            string expected = Snapshot(Session(card)); Finish(task, 1);
            Assert(Snapshot(Session(card)) == expected && accepted == 0 && !animation.Enabled,
                "Stale response changed completed history or notified the monitor card");
        }),
        ("L18 repeated clear and disposal are idempotent", () =>
        {
            using var card = Card(); var task = Probe(card); card.ClearMonitor(); card.ClearMonitor();
            card.Dispose(); card.Dispose(); Finish(task, 0);
            Assert(Session(card).Target == "" && Session(card).Statistics.Attempts == 0, "Repeated teardown mutated state");
        }),
        ("L19 duplicate completion cannot be counted twice", () =>
        {
            using var card = Card(); var task = Probe(card); Finish(task, 0);
            Assert(!ControlledPing.Requests[0].Completion.TrySetResult(new(false, 0)), "Completed request accepted second result");
            Drain(task);
            Assert(Session(card).Statistics.Attempts == 1 && Session(card).Statistics.Failures == 0, "Double counted completion");
        }),
        ("L20 scheduler dispatches one accepted request per tick", () =>
        {
            var scheduler = new ControlledScheduler();
            using var session = new MonitorSession(new ControlledPing(), scheduler);
            var firstAccepted = new TaskCompletionSource();
            var secondAccepted = new TaskCompletionSource();
            session.Changed += accepted =>
            {
                if (accepted && session.Statistics.Attempts == 1) firstAccepted.SetResult();
                if (accepted && session.Statistics.Attempts == 2) secondAccepted.SetResult();
            };
            session.Start("127.0.0.1"); scheduler.Fire(); scheduler.Fire();
            Assert(ControlledPing.Requests.Count == 1, "Tick overlapped request");
            Finish(firstAccepted.Task, 0);
            scheduler.Fire(); Assert(ControlledPing.Requests.Count == 2, "Next tick did not probe");
            Finish(secondAccepted.Task, 1);
            session.Pause(); scheduler.Fire();
            Assert(session.Statistics.Attempts == 2 && ControlledPing.Requests.Count == 2, "Paused tick sent request");
        }),
        ("L21 failed old generation cannot affect new successful session", () =>
        {
            using var card = Card(); var old = Probe(card); Session(card).Start("::1"); var current = Probe(card);
            Finish(current, 1, latency: 9); string expected = Snapshot(Session(card));
            ControlledPing.Requests[0].Completion.SetException(new IOException("old target failed")); Drain(old);
            Assert(Snapshot(Session(card)) == expected, "Old transport error corrupted new statistics");
        }),
        ("L22 clear then restart same hostname rejects old reply", () =>
        {
            using var card = Card(); var old = Probe(card); card.ClearMonitor(); Session(card).Start("127.0.0.1");
            var current = Probe(card); Finish(current, 1, latency: 8); Finish(old, 0, latency: 99);
            Assert(Session(card).Statistics.History.SequenceEqual(new long?[] { 8 }), "Address equality accepted old session");
        }),
        ("L23 same-target Ping preserves completed statistics", () =>
        {
            using var card = Card(); Finish(Probe(card), 0, latency: 12);
            var accepted = new TaskCompletionSource();
            Session(card).Changed += response => { if (response) accepted.SetResult(); };
            Field<TextBox>(card, "_address").Text = "127.0.0.1"; Call(card, "StartOrPing");
            Assert(Session(card).Statistics.History.SequenceEqual(new long?[] { 12 }) && ControlledPing.Requests.Count == 2,
                "Same-target Ping reset history or failed to send");
            Finish(accepted.Task, 1, latency: 50);
            Assert(Session(card).Statistics.History.SequenceEqual(new long?[] { 12, 50 }), "Restart completion corrupted history");
        })
    ];

}
