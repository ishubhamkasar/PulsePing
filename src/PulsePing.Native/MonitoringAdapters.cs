// Copyright (C) 2026 Shubham Kasar
// SPDX-License-Identifier: GPL-3.0-only
using System.Net.NetworkInformation;

namespace PulsePingNative;

internal sealed class NativePingTransport : IPingTransport
{
    public async Task<ProbeResult> SendAsync(string target, int timeoutMs, CancellationToken cancellationToken)
    {
        using var ping = new Ping();
        var reply = await ping.SendPingAsync(target, TimeSpan.FromMilliseconds(timeoutMs),
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return new(reply.Status == IPStatus.Success, reply.RoundtripTime);
    }
}

internal sealed class WinFormsMonitorScheduler : IMonitorScheduler
{
    private readonly System.Windows.Forms.Timer _timer = new();
    public event Action? Tick;
    public WinFormsMonitorScheduler() => _timer.Tick += (_, _) => Tick?.Invoke();
    public void Start(int intervalMs) { _timer.Interval = intervalMs; _timer.Start(); }
    public void Stop() => _timer.Stop();
    public void Dispose() { _timer.Stop(); _timer.Dispose(); Tick = null; }
}
