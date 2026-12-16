// Copyright (C) 2026 Shubham Kasar
// SPDX-License-Identifier: GPL-3.0-only
namespace PulsePingNative;

// UI-thread-owned entries retain the same card/session across view moves.
internal sealed class HostRegistry
{
    internal sealed class Host(MonitorCard card)
    {
        public Guid Id { get; } = Guid.NewGuid();
        public MonitorCard Card { get; } = card;
        public DetachedMonitorWindow? Window { get; set; }
    }

    private readonly int _thread = Environment.CurrentManagedThreadId;
    private readonly List<Host> _hosts = [];
    public Host[] All { get { VerifyAccess(); return _hosts.ToArray(); } }
    public void VerifyAccess()
    {
        if (Environment.CurrentManagedThreadId != _thread)
            throw new InvalidOperationException("Host views must be accessed on their owning UI thread.");
    }
    public Host? Find(MonitorCard card) { VerifyAccess(); return _hosts.Find(h => ReferenceEquals(h.Card, card)); }
    public Host Add(MonitorCard card)
    {
        VerifyAccess();
        if (card.IsDisposed || Find(card) is not null) throw new InvalidOperationException("Monitor already registered or disposed.");
        var host = new Host(card); _hosts.Add(host); return host;
    }
    public bool Remove(Host host) { VerifyAccess(); return _hosts.Remove(host); }
}

internal sealed class DetachedMonitorWindow : Form
{
    internal Action? ReturnToDashboard;
    internal Action? RefreshTitleBar;
    // The popped-out monitor carries its own ping log (Modern style), holding only its host.
    internal PingLogPanel? PingLog;
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RefreshTitleBar?.Invoke();
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel) ReturnToDashboard?.Invoke();
    }
    protected override void Dispose(bool disposing)
    {
        // Also support disposal before Show/handle creation and direct disposal.
        if (disposing) ReturnToDashboard?.Invoke();
        base.Dispose(disposing);
    }
}
