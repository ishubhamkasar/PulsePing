// Netping Pro - native Windows ICMP monitor
// Copyright (C) 2026 Shubham Kasar
// SPDX-License-Identifier: GPL-3.0-only
using System.Text.Json;

namespace PulsePingNative;

// App-wide preferences: the defaults new monitors start with, and the chosen theme.
// Stored beside the monitor library in %LOCALAPPDATA%\Netping Pro\settings.json.
internal sealed record AppSettings(int DefaultIntervalSeconds = 1, int DefaultTimeoutMs = 900, bool DarkTheme = false,
    VisualStyle Style = VisualStyle.Modern, bool PingLogOpen = true)
{
    public const int MaxFileBytes = 16 * 1024;
    public static AppSettings Defaults { get; } = new();

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Netping Pro", "settings.json");

    public AppSettings Normalized() => this with
    {
        DefaultIntervalSeconds = Math.Clamp(DefaultIntervalSeconds, 1, 60),
        DefaultTimeoutMs = Math.Clamp(DefaultTimeoutMs, 100, 5000),
        Style = Enum.IsDefined(Style) ? Style : VisualStyle.Modern
    };

    // A missing, oversized or damaged file falls back to the defaults; it never blocks startup.
    public static AppSettings Load(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length > MaxFileBytes) return Defaults;
            var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path));
            return (loaded ?? Defaults).Normalized();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return Defaults;
        }
    }

    // Writes through a temporary file so a crash mid-save cannot leave a truncated file.
    public void Save(string path)
    {
        string directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        string staging = Path.Combine(directory, $".settings-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(staging, JsonSerializer.Serialize(Normalized(), new JsonSerializerOptions { WriteIndented = true }));
            File.Move(staging, path, overwrite: true);
        }
        finally
        {
            try { if (File.Exists(staging)) File.Delete(staging); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }
}
