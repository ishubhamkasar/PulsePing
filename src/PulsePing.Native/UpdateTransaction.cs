// Copyright (C) 2026 Shubham Kasar
// SPDX-License-Identifier: GPL-3.0-only
namespace PulsePingNative;

internal interface IUpdateLaunch : IDisposable
{
    bool WaitUntilReady(TimeSpan timeout);
    bool StopForRecovery();
}

internal static class UpdateTransaction
{
    internal static void Restore(string target, string backup, string originalHash, string updateHash, Func<string, string> hash)
    {
        string current = hash(target);
        if (current.Equals(originalHash, StringComparison.OrdinalIgnoreCase)) return;
        if (!current.Equals(updateHash, StringComparison.OrdinalIgnoreCase) ||
            !hash(backup).Equals(originalHash, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Recovery files changed. Preserve the backup and recover manually.");
        File.Replace(backup, target, null);
    }

    // The backup must survive every failure until recovery or readiness is proven.
    internal static void Execute(Action replace, Func<IUpdateLaunch> launch,
        Action restore, Action cleanup, TimeSpan timeout)
    {
        replace();
        IUpdateLaunch? child = null;
        try
        {
            child = launch();
            if (!child.WaitUntilReady(timeout))
                throw new IOException("The updated app did not confirm that its window was ready.");
        }
        catch (Exception failure)
        {
            if (child is not null && !child.StopForRecovery())
                throw new IOException("The updated app could not be stopped safely. The original backup was retained for recovery.", failure);
            try { restore(); }
            catch (Exception recovery)
            {
                throw new IOException("Automatic recovery could not finish. The original backup was retained; close the app before recovering it.",
                    new AggregateException(failure, recovery));
            }
            throw new IOException("The update did not become ready. The original application was restored.", failure);
        }
        finally { child?.Dispose(); }
        // Failure to remove temporary files must not roll back a healthy app.
        try { cleanup(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
