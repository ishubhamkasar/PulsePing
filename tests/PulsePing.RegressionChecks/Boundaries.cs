// These aliases affect only this test compilation, not the application project.
global using Ping = PulsePingChecks.ControlledPing;
global using PingReply = PulsePingChecks.ControlledReply;
global using Form = PulsePingChecks.HeadlessForm;
global using OpenFileDialog = PulsePingChecks.ControlledFileDialog;
global using SaveFileDialog = PulsePingChecks.ControlledFileDialog;
global using MessageBox = PulsePingChecks.RecordedMessageBox;

using System.Net.NetworkInformation;

namespace PulsePingChecks;

internal sealed record ControlledReply(IPStatus Status, long RoundtripTime);

internal sealed class ControlledPing : IDisposable
{
    internal sealed record Request(string Target, int Timeout, TaskCompletionSource<ControlledReply> Completion);
    internal static readonly List<Request> Requests = [];
    public Task<ControlledReply> SendPingAsync(string target, int timeout)
    {
        var completion = new TaskCompletionSource<ControlledReply>();
        Requests.Add(new(target, timeout, completion));
        return completion.Task;
    }
    public void Dispose() { }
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
