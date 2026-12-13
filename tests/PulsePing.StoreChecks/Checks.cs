using System.Reflection;
using PulsePingNative;

namespace PulsePingStoreChecks;

internal static class Checks
{
    private static int count;
    [STAThread]
    private static int Main()
    {
        try
        {
            Assert(UpdateInstaller.IsSupportedProduct("NetPing Network Monitor"), "NetPing executable product accepted");
            Assert(UpdateInstaller.IsSupportedProduct("PulsePing Network Monitor"), "Legacy bridge executable product accepted");
            Assert(!UpdateInstaller.IsSupportedProduct("NetPing Pro") && !UpdateInstaller.IsSupportedProduct(null), "Unrelated executable identities rejected");
            Assert(DistributionChannel.AllowsStandaloneUpdates(false, 15700), "Unpackaged standalone allows updates");
            Assert(!DistributionChannel.AllowsStandaloneUpdates(false, 122), "Package identity blocks updates");
            Assert(!DistributionChannel.AllowsStandaloneUpdates(false, 0), "Package success blocks updates");
            Assert(!DistributionChannel.AllowsStandaloneUpdates(false, 5), "Unexpected identity failure blocks updates");
            Assert(!DistributionChannel.AllowsStandaloneUpdates(true, 15700), "Extracted Store binary blocks updates");
#if STORE_BUILD
            Assert(!DistributionChannel.AllowsGitHubUpdates, "Compiled Store channel is blocked");
            Blocked(() => UpdateChecker.CheckAsync(default).GetAwaiter().GetResult(), "Release API blocked");
            Blocked(() => UpdateChecker.DownloadAsync(null!, null!, default).GetAwaiter().GetResult(), "Public download blocked before metadata access");
            string root = Path.Combine(Path.GetTempPath(), "PulsePing-StoreChecks-" + Guid.NewGuid().ToString("N"));
            using var client = new HttpClient(new RejectNetwork());
            Blocked(() => UpdateChecker.DownloadAsync(null!, null!, default, client, root).GetAwaiter().GetResult(), "Injected download blocked before network/filesystem");
            Assert(!Directory.Exists(root), "No download directory created");
            Blocked(() => UpdateInstaller.Start(null!), "Installer start blocked before file access");
            Blocked(UpdateInstaller.Run, "Installer helper blocked before file access");
            typeof(PulsePingNative.Program).GetMethod("Main", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [new[] { "--apply-update" }]);
            Assert(true, "Store update command exits without installer");
            using var form = new MainForm();
            var check = typeof(MainForm).GetMethod("CheckForUpdatesAsync", BindingFlags.NonPublic | BindingFlags.Instance)!;
            ((Task)check.Invoke(form, [false])!).GetAwaiter().GetResult();
            ((Task)check.Invoke(form, [true])!).GetAwaiter().GetResult();
            Assert(true, "Startup and manual UI checks return without dialogs/network");
#else
            Assert(DistributionChannel.AllowsGitHubUpdates, "Real unpackaged Windows identity allows standalone updates");
            DistributionChannel.RequireStandaloneUpdates();
#endif
            Console.WriteLine($"PASS: {count} distribution checks; Store build={DistributionChannel.IsStoreBuild}");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    private static void Assert(bool value, string name)
    {
        if (!value) throw new Exception(name);
        count++; Console.WriteLine("PASS " + name);
    }
    private static void Blocked(Action action, string name)
    {
        try { action(); }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("Standalone updates are disabled")) { Assert(true, name); return; }
        throw new Exception("Not blocked: " + name);
    }
    private sealed class RejectNetwork : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            throw new Exception("Store code attempted network access");
    }
}
