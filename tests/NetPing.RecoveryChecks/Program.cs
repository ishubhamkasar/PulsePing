using PulsePingNative;
using System.Diagnostics;

if (args.Length == 4 && args[3] == "impostor")
{
    await UpdateReadiness.SignalAsync(args[1], args[2]);
    return 0;
}

if (args.Length == 3 && args[0] == "--update-ready")
{
    string? mode = Environment.GetEnvironmentVariable("NETPING_RECOVERY_FIXTURE");
    if (mode == "exit") return 0;
    if (mode == "impostor")
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
        foreach (string argument in args) start.ArgumentList.Add(argument);
        start.ArgumentList.Add("impostor");
        using var impostor = Process.Start(start)!;
        await impostor.WaitForExitAsync();
    }
    else if (mode != "silent") await UpdateReadiness.SignalAsync(args[1], mode == "wrong" ? new string('0', 64) : args[2]);
    await Task.Delay(TimeSpan.FromMinutes(1));
    return 0;
}

int passed = 0;
void Check(bool condition, string label)
{
    if (!condition) throw new Exception(label);
    Console.WriteLine("PASS " + label); passed++;
}
string root = Path.Combine(Path.GetTempPath(), "NetPing-recovery-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    foreach (string mode in new[] { "healthy", "launch-throws", "early-exit", "timeout", "stop-fails", "restore-fails", "cleanup-fails", "replace-fails" })
    {
        string folder = Path.Combine(root, mode); Directory.CreateDirectory(folder);
        string target = Path.Combine(folder, "app.exe"), candidate = Path.Combine(folder, "new.exe"), backup = Path.Combine(folder, "original.bak");
        File.WriteAllText(target, "ORIGINAL"); File.WriteAllText(candidate, "UPDATE");
        bool cleaned = false, restored = false, failed = false;
        var child = new FakeLaunch(mode is "healthy" or "cleanup-fails", mode != "stop-fails");
        try
        {
            UpdateTransaction.Execute(
                () => { if (mode == "replace-fails") throw new IOException("replace fixture"); File.Replace(candidate, target, backup); },
                () => mode == "launch-throws" ? throw new IOException("launch fixture") : child,
                () => { if (mode == "restore-fails") throw new IOException("locked fixture"); File.Replace(backup, target, null); restored = true; },
                () => { if (mode == "cleanup-fails") throw new IOException("cleanup fixture"); cleaned = true; File.Delete(backup); },
                TimeSpan.FromSeconds(1));
        }
        catch (IOException) { failed = true; }
        if (mode is "healthy" or "cleanup-fails")
            Check(!failed && !restored && File.ReadAllText(target) == "UPDATE" && (mode == "cleanup-fails" ? File.Exists(backup) : cleaned), mode);
        else if (mode is "stop-fails" or "restore-fails")
            Check(failed && !cleaned && File.ReadAllText(backup) == "ORIGINAL", mode + " retains last known-good backup");
        else
            Check(failed && !cleaned && File.ReadAllText(target) == "ORIGINAL", mode + " preserves/restores original");
    }
    // Real child processes and Windows named pipes exercise the production handshake.
    foreach (string mode in new[] { "healthy", "exit", "wrong", "silent", "impostor" })
    {
        Environment.SetEnvironmentVariable("NETPING_RECOVERY_FIXTURE", mode);
        using var child = new UpdateReadiness(Environment.ProcessPath!);
        bool ready;
        try { ready = child.WaitUntilReady(TimeSpan.FromSeconds(2)); }
        finally { Check(child.StopForRecovery(), mode + " exact child stopped"); }
        Check(ready == (mode == "healthy"), mode + " native readiness result");
    }
    string recoveryTarget = Path.Combine(root, "recovery.exe"), recoveryBackup = Path.Combine(root, "recovery.bak");
    File.WriteAllText(recoveryTarget, "UPDATE"); File.WriteAllText(recoveryBackup, "ORIGINAL");
    UpdateTransaction.Restore(recoveryTarget, recoveryBackup, "ORIGINAL", "UPDATE", File.ReadAllText);
    UpdateTransaction.Restore(recoveryTarget, recoveryBackup, "ORIGINAL", "UPDATE", File.ReadAllText);
    Check(File.ReadAllText(recoveryTarget) == "ORIGINAL", "repeated recovery is idempotent even after backup consumed");
    File.WriteAllText(recoveryTarget, "NEWER"); File.WriteAllText(recoveryBackup, "ORIGINAL");
    bool rejected = false;
    try { UpdateTransaction.Restore(recoveryTarget, recoveryBackup, "ORIGINAL", "UPDATE", File.ReadAllText); }
    catch (IOException) { rejected = true; }
    Check(rejected && File.ReadAllText(recoveryTarget) == "NEWER" && File.ReadAllText(recoveryBackup) == "ORIGINAL", "recovery preserves newer target and original backup");
    if (args.Length == 2 && args[0] == "--application")
    {
        Environment.SetEnvironmentVariable("NETPING_RECOVERY_FIXTURE", null);
        string target = Path.Combine(root, "NetPing.exe"), staged = Path.Combine(root, "candidate.exe"), backup = Path.Combine(root, "previous.exe");
        File.WriteAllText(target, "ORIGINAL FIXTURE"); File.Copy(Path.GetFullPath(args[1]), staged);
        UpdateReadiness? actual = null;
        try
        {
            UpdateTransaction.Execute(() => File.Replace(staged, target, backup),
                () => actual = new UpdateReadiness(target),
                () => File.Replace(backup, target, null), () => File.Delete(backup), TimeSpan.FromSeconds(20));
            Check(!File.Exists(backup) && new FileInfo(target).Length > 1024, "published WinForms app confirms readiness after real fixture replacement");
        }
        finally
        {
            // Execute disposes the process handle, so locate only our fixture process by its full path.
            foreach (var process in Process.GetProcessesByName("NetPing"))
            {
                using (process)
                {
                    try { if (process.MainModule?.FileName == target) { process.Kill(); process.WaitForExit(10000); } }
                    catch (System.ComponentModel.Win32Exception) { }
                }
            }
        }
    }
    Console.WriteLine($"TOTAL {passed}; PASS {passed}; FAIL 0");
    Console.WriteLine("Fixtures retained: " + root);
    return 0;
}
catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
finally { Environment.SetEnvironmentVariable("NETPING_RECOVERY_FIXTURE", null); }

sealed class FakeLaunch(bool ready, bool stopped) : IUpdateLaunch
{
    public bool WaitUntilReady(TimeSpan timeout) => ready;
    public bool StopForRecovery() => stopped;
    public void Dispose() { }
}
