using System.Text.Json;
using System.Threading.Channels;

namespace PulsePingNative;

internal sealed record StatusEntry(DateTime Time, string Host, string Status);
internal sealed record ProbeLogEntry(DateTime Time, string Host, bool Success, long? LatencyMs);
internal sealed record FavoriteSet(string Name, HostDefinition[] Hosts);

internal sealed class MonitorHistory
{
    private string _host = "";
    private bool? _online;
    private bool? _lastResult;
    private int _consecutive;
    private int _misses;
    private bool _alerted;

    internal void Reset(string host)
    {
        _host = host;
        _online = null;
        _lastResult = null;
        _consecutive = 0;
        _misses = 0;
        _alerted = false;
    }

    internal (StatusEntry? Transition, string? Alert) Record(string host, PingEvent sample, int threshold)
    {
        if (!string.Equals(_host, host, StringComparison.OrdinalIgnoreCase)) Reset(host);
        _consecutive = _lastResult == sample.Success ? Math.Min(_consecutive + 1, 60) : 1;
        _lastResult = sample.Success;
        StatusEntry? transition = _consecutive >= 2 && _online != sample.Success
            ? new StatusEntry(sample.Time, host, sample.Success ? "Online" : "Offline")
            : null;
        if (transition is not null) _online = sample.Success;
        string? alert = null;
        if (sample.Success)
        {
            _misses = 0;
            if (_alerted && _consecutive >= 2)
            {
                alert = "Recovered";
                _alerted = false;
            }
        }
        else if (!_alerted && ++_misses >= threshold)
        {
            _alerted = true;
            alert = "Unreachable";
        }
        return (transition, alert);
    }
}

internal sealed class MonitorLibrary
{
    private readonly string _path;
    internal Dictionary<string, string> Aliases { get; } = new(StringComparer.OrdinalIgnoreCase);
    internal List<FavoriteSet> Favorites { get; } = [];

    internal MonitorLibrary(string path) => _path = path;

    private sealed record Data(Dictionary<string, string> Aliases, List<FavoriteSet> Favorites);

    internal static bool IsHost(string? value) =>
        !string.IsNullOrWhiteSpace(value) && Uri.CheckHostName(value) != UriHostNameType.Unknown;

    internal static bool ValidDefinition(HostDefinition? host) => host is not null &&
        IsHost(host.Address?.Trim()) && host.IntervalSeconds is >= 1 and <= 60 && host.TimeoutMs is >= 100 and <= 5000;

    internal string Resolve(string name) => Aliases.TryGetValue(name, out string? address) ? address : name;

    internal void Load()
    {
        using var input = File.OpenRead(_path);
        if (input.Length == 0) return;
        if (input.Length > 1024 * 1024) throw new InvalidDataException("The monitor library exceeds 1 MiB.");
        var data = JsonSerializer.Deserialize<Data>(input);
        if (data?.Aliases is null || data.Favorites is null ||
            data.Aliases.Count > 128 || data.Favorites.Count > 32 ||
            data.Aliases.Any(pair => !ValidName(pair.Key) || !IsHost(pair.Value)) ||
            data.Favorites.Any(set => set is null || !ValidName(set.Name) || set.Hosts is null ||
                set.Hosts.Length is < 1 or > 64 || !set.Hosts.All(ValidDefinition)) ||
            data.Aliases.Keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() != data.Aliases.Count ||
            data.Favorites.Select(set => set.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != data.Favorites.Count)
            throw new InvalidDataException("The monitor library contains invalid entries.");

        Aliases.Clear();
        foreach (var pair in data.Aliases) Aliases.Add(pair.Key, pair.Value);
        Favorites.Clear();
        Favorites.AddRange(data.Favorites);
    }

    internal static bool ValidName(string? name) => !string.IsNullOrWhiteSpace(name) &&
        name.Length <= 64 && !name.Any(char.IsControl);

    internal void Save()
    {
        string folder = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(folder);
        string temporary = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            byte[] contents = JsonSerializer.SerializeToUtf8Bytes(new Data(Aliases, Favorites));
            if (contents.Length > 1024 * 1024) throw new InvalidDataException("The monitor library exceeds 1 MiB.");
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                output.Write(contents);
                output.Flush(flushToDisk: true);
            }
            if (File.Exists(_path)) File.Replace(temporary, _path, null);
            else File.Move(temporary, _path);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }
}

internal sealed class ProbeLog
{
    private readonly Channel<ProbeLogEntry> _queue = Channel.CreateBounded<ProbeLogEntry>(1024);
    internal Task Completion { get; }

    internal ProbeLog(string path)
    {
        var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 4096, useAsync: true);
        Completion = Task.Run(async () =>
        {
            await using (output)
            await using (var writer = new StreamWriter(output))
            {
                long bytes = 0;
                await foreach (var entry in _queue.Reader.ReadAllAsync())
                {
                    string line = JsonSerializer.Serialize(entry);
                    bytes += System.Text.Encoding.UTF8.GetByteCount(line) + 2;
                    if (bytes > 10 * 1024 * 1024)
                        throw new IOException("The 10 MiB log limit was reached. Start a new log to continue.");
                    await writer.WriteLineAsync(line);
                    if (!_queue.Reader.TryPeek(out _)) await writer.FlushAsync();
                }
            }
        });
    }

    internal bool TryWrite(ProbeLogEntry entry) => !Completion.IsCompleted && _queue.Writer.TryWrite(entry);
    internal void Stop() => _queue.Writer.TryComplete();
}
