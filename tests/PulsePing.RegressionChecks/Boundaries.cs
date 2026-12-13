// These aliases affect only this test compilation, not the application project.
global using Form = PulsePingChecks.HeadlessForm;
global using OpenFileDialog = PulsePingChecks.ControlledFileDialog;
global using SaveFileDialog = PulsePingChecks.ControlledFileDialog;
global using MessageBox = PulsePingChecks.RecordedMessageBox;

using PulsePingNative;
using System.Collections.Concurrent;

namespace PulsePingChecks;

internal sealed class ControlledUiContext : SynchronizationContext
{
    private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> _queue = new();
    public override void Post(SendOrPostCallback callback, object? state) => _queue.Enqueue((callback, state));
    public void Pump()
    {
        while (_queue.TryDequeue(out var work)) work.Callback(work.State);
    }
}

internal sealed class ControlledPing : IPingTransport
{
    internal sealed record Request(string Target, int Timeout, CancellationToken Token, TaskCompletionSource<ProbeResult> Completion);
    internal static readonly List<Request> Requests = [];
    public Task<ProbeResult> SendAsync(string target, int timeout, CancellationToken cancellationToken)
    {
        // Deliberately ignore cancellation to exercise generation validation.
        var completion = new TaskCompletionSource<ProbeResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        Requests.Add(new(target, timeout, cancellationToken, completion));
        return completion.Task;
    }
}

internal sealed class ControlledScheduler : IMonitorScheduler
{
    public event Action? Tick;
    public bool Running { get; private set; }
    public bool Disposed { get; private set; }
    public int IntervalMs { get; private set; }
    public void Start(int intervalMs) { IntervalMs = intervalMs; Running = true; }
    public void Stop() => Running = false;
    public void Fire() { if (Running) Tick?.Invoke(); }
    public void Dispose() { Stop(); Disposed = true; Tick = null; }
}

// Retain real WinForms controls/layout and production window ownership code,
// but suppress native display, activation and modal loops (including Shown).
internal class HeadlessForm : System.Windows.Forms.Form
{
    internal static readonly List<HeadlessForm> Instances = [];
    public HeadlessForm() => Instances.Add(this);
    public new void Show() { }
    public new void Activate() { }
    public new DialogResult ShowDialog(IWin32Window? owner) => DialogResult.Cancel;
}

internal sealed class ControlledFileDialog : IDisposable
{
    internal static string SelectedPath = "";
    internal static DialogResult Result = DialogResult.OK;
    public string Title { get; set; } = "";
    public string Filter { get; set; } = "";
    public string FileName { get; set; } = "";
    public DialogResult ShowDialog(IWin32Window owner)
    {
        FileName = SelectedPath;
        return Result;
    }
    public void Dispose() { }
}

internal static class RecordedMessageBox
{
    internal static readonly List<string> Messages = [];
    public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
    {
        Messages.Add(caption + ": " + text);
        return DialogResult.No; // Never consent to a download or installation.
    }
    public static DialogResult Show(IWin32Window? owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        => Show(text, caption, buttons, icon);
}
