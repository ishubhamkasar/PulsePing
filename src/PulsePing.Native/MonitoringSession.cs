// Copyright (C) 2026 Shubham Kasar
// SPDX-License-Identifier: GPL-3.0-only
namespace PulsePingNative;

internal readonly record struct ProbeResult(bool Success, long Latency);

internal interface IPingTransport
{
    Task<ProbeResult> SendAsync(string target, int timeoutMs, CancellationToken cancellationToken);
}

internal interface IMonitorScheduler : IDisposable
{
    event Action? Tick;
    void Start(int intervalMs);
    void Stop();
}

internal sealed class MonitorStatistics
{
    private readonly List<PingEvent> _events = [];
    private readonly List<long?> _history = [];
    public IReadOnlyList<PingEvent> Events { get; }
    public IReadOnlyList<long?> History { get; }
    public long Attempts { get; private set; }
    public long Failures { get; private set; }
    public double LossPercent => Attempts == 0 ? 0 : Failures * 100.0 / Attempts;
    public double? AverageLatency => _history.Where(x => x.HasValue).Select(x => (double?)x!.Value).Average();

    public MonitorStatistics()
    {
        Events = _events.AsReadOnly();
        History = _history.AsReadOnly();
    }

    internal void Reset()
    {
        Attempts = Failures = 0;
        _events.Clear(); _history.Clear();
    }

    internal void Record(ProbeResult result, DateTime time)
    {
        long latency = result.Success ? Math.Max(1, result.Latency) : 0;
        Attempts++;
        if (!result.Success) Failures++;
        _events.Add(new(time, result.Success, latency));
        _history.Add(result.Success ? latency : null);
        if (_events.Count > 50) _events.RemoveAt(0);
        if (_history.Count > 60) _history.RemoveAt(0);
    }
}

// All lifecycle operations, acceptance checks, state mutations and notifications
// run on the owning UI thread. Only the transport may execute off that thread.
internal sealed class MonitorSession : IDisposable
{
    private readonly IPingTransport _transport;
    private readonly IMonitorScheduler _scheduler;
    private readonly Func<DateTime> _now;
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;
    private long _generation;
    private CancellationTokenSource? _request;
    private bool _disposed;
    public string Target { get; private set; } = "";
    public string Status { get; private set; } = "";
    public bool Paused { get; private set; }
    public int IntervalSeconds { get; private set; } = 1;
    public int TimeoutMs { get; private set; } = 900;
    public MonitorStatistics Statistics { get; } = new();
    public event Action<bool>? Changed; // true only for an accepted response

    public MonitorSession(IPingTransport transport, IMonitorScheduler scheduler, Func<DateTime>? now = null)
    {
        _transport = transport;
        _scheduler = scheduler;
        _now = now ?? (() => DateTime.Now);
        _scheduler.Tick += OnTick;
    }

    private void VerifyAccess()
    {
        if (Environment.CurrentManagedThreadId != _ownerThread)
            throw new InvalidOperationException("MonitorSession must be accessed on its owning UI thread.");
    }

    private void InvalidateGeneration()
    {
        _generation++;
        var old = _request;
        _request = null;
        // The request owns disposal until its completion; cancellation is advisory.
        old?.Cancel();
    }

    public void Configure(int intervalSeconds, int timeoutMs)
    {
        VerifyAccess();
        if (_disposed) return;
        IntervalSeconds = Math.Clamp(intervalSeconds, 1, 60);
        TimeoutMs = Math.Clamp(timeoutMs, 100, 5000);
        if (!Paused && Target.Length != 0) _scheduler.Start(IntervalSeconds * 1000);
    }

    public void Start(string target, bool newStatisticsSession = false)
    {
        VerifyAccess();
        if (_disposed) return;
        target = target.Trim();
        if (target.Length == 0) { Clear(); return; }
        InvalidateGeneration();
        if (newStatisticsSession || !string.Equals(Target, target, StringComparison.OrdinalIgnoreCase)) Statistics.Reset();
        Target = target;
        Paused = false;
        Status = "Waiting";
        _scheduler.Start(IntervalSeconds * 1000);
        Changed?.Invoke(false);
    }

    public void Pause()
    {
        VerifyAccess();
        if (_disposed) return;
        InvalidateGeneration();
        _scheduler.Stop();
        Paused = true;
        Status = Target.Length == 0 ? "" : "Paused";
        Changed?.Invoke(false);
    }

    public void Resume()
    {
        VerifyAccess();
        if (_disposed || !Paused || Target.Length == 0) return;
        Start(Target);
    }

    public void Clear()
    {
        VerifyAccess();
        if (_disposed) return;
        InvalidateGeneration();
        _scheduler.Stop();
        Target = Status = "";
        Paused = false;
        Statistics.Reset();
        Changed?.Invoke(false);
    }

    private void OnTick() => _ = ProbeAsync();

    public async Task ProbeAsync()
    {
        VerifyAccess();
        if (_disposed || Paused || Target.Length == 0 || _request is not null) return;
        // Do not permit a pool-thread continuation to mutate state when a caller
        // forgot to install the UI/test synchronization context.
        if (SynchronizationContext.Current is null || SynchronizationContext.Current.GetType() == typeof(SynchronizationContext))
            throw new InvalidOperationException("An owner-thread synchronization context is required to probe.");
        long generation = _generation;
        string target = Target;
        using var request = new CancellationTokenSource();
        _request = request;
        Status = "Waiting";
        Changed?.Invoke(false);
        try
        {
            ProbeResult result;
            try
            {
                // Intentionally capture UI context. No validity check occurs on
                // the transport thread, and no UI update is posted after checking.
                result = await _transport.SendAsync(target, TimeoutMs, request.Token);
            }
            catch (OperationCanceledException)
            {
                VerifyAccess();
                if (!_disposed && generation == _generation && ReferenceEquals(_request, request))
                {
                    Status = "Waiting";
                    Changed?.Invoke(false);
                }
                return; // Cancellation is not packet loss.
            }
            catch (Exception) { result = new(false, 0); }

            VerifyAccess();
            if (_disposed || Paused || generation != _generation || !ReferenceEquals(_request, request)) return;
            Statistics.Record(result, _now());
            Status = result.Success ? "Online" : "Offline";
            Changed?.Invoke(true);
        }
        finally
        {
            VerifyAccess();
            if (ReferenceEquals(_request, request)) _request = null;
        }
    }

    public void Dispose()
    {
        VerifyAccess();
        if (_disposed) return;
        _disposed = true;
        InvalidateGeneration();
        _scheduler.Tick -= OnTick;
        _scheduler.Dispose();
        Changed = null;
    }
}
