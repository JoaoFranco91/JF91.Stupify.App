using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Playback;
using JF91.Stupify.App.Core.Enums;

namespace JF91.Stupify.App.Desktop.Playback;

public sealed class DesktopPlaybackSettingsStore : IPlaybackSettingsStore
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly object _gate = new();

    public DesktopPlaybackSettingsStore(string appFolderName = "Stupify")
    {
        var baseDir = GetAppDataDir(appFolderName);
        Directory.CreateDirectory(baseDir);

        _filePath = Path.Combine(baseDir, "playback_settings.json");
    }

    public async Task<PlaybackSettingsDto> GetAsync(CancellationToken ct = default)
    {
        try
        {
            string path;
            lock (_gate) path = _filePath;

            if (!File.Exists(path))
                return Default();

            await using var fs = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var dto = await JsonSerializer.DeserializeAsync<PlaybackSettingsDto>(fs, JsonOpts, ct);

            if (dto is null)
                return Default();

            // Clamp RepeatMode (same idea as Android)
            var repeatInt = (int)dto.RepeatMode;
            var repeat = Enum.IsDefined(typeof(RepeatMode), repeatInt)
                ? (RepeatMode)repeatInt
                : RepeatMode.Off;

            return new PlaybackSettingsDto
            {
                ShuffleEnabled = dto.ShuffleEnabled,
                RepeatMode = repeat
            };
        }
        catch
        {
            // best-effort: never crash app due to settings I/O
            return Default();
        }
    }

    public async Task SaveAsync(PlaybackSettingsDto settings, CancellationToken ct = default)
    {
        try
        {
            // Clamp RepeatMode before persisting
            var repeatInt = (int)settings.RepeatMode;
            var repeat = Enum.IsDefined(typeof(RepeatMode), repeatInt)
                ? (RepeatMode)repeatInt
                : RepeatMode.Off;

            var normalized = new PlaybackSettingsDto
            {
                ShuffleEnabled = settings.ShuffleEnabled,
                RepeatMode = repeat
            };

            string path;
            lock (_gate) path = _filePath;

            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            var tmp = path + ".tmp";

            await using (var fs = File.Open(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(fs, normalized, JsonOpts, ct);
                await fs.FlushAsync(ct);
            }

            // Replace existing file (best-effort atomic)
            if (File.Exists(path))
                File.Delete(path);

            File.Move(tmp, path);
        }
        catch
        {
            // best-effort: ignore write failures (disk full, permissions, etc.)
        }
    }

    private static PlaybackSettingsDto Default() => new PlaybackSettingsDto
    {
        ShuffleEnabled = false,
        RepeatMode = RepeatMode.Off
    };

    private static string GetAppDataDir(string appName)
    {
        // Windows: %LOCALAPPDATA%
        // macOS:   ~/Library/Application Support
        // Linux:   ~/.local/share
        var baseDir =
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(baseDir))
            baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        if (string.IsNullOrWhiteSpace(baseDir))
            baseDir = AppContext.BaseDirectory;

        return Path.Combine(baseDir, appName);
    }
}