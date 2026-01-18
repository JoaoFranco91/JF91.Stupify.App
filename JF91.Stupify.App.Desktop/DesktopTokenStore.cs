using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Auth;

namespace JF91.Stupify.App.Desktop;

public sealed class DesktopTokenStore : ITokenStore
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly object _gate = new();

    public DesktopTokenStore(string appFolderName = "Stupify")
    {
        var baseDir = GetAppDataDir(appFolderName);
        Directory.CreateDirectory(baseDir);

        _filePath = Path.Combine(baseDir, "auth_token.json");
    }

    public Task SaveAsync(string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return Task.CompletedTask;

        return SaveInternalAsync(token.Trim(), ct);
    }

    public async Task<string?> GetAsync(CancellationToken ct = default)
    {
        try
        {
            string path;
            lock (_gate) path = _filePath;

            if (!File.Exists(path))
                return null;

            await using var fs = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);

            var doc = await JsonSerializer.DeserializeAsync<TokenDoc>(fs, JsonOpts, ct);
            var token = doc?.Token;

            return string.IsNullOrWhiteSpace(token) ? null : token;
        }
        catch
        {
            // best-effort: never crash app due to token I/O
            return null;
        }
    }

    public Task ClearAsync(CancellationToken ct = default)
    {
        try
        {
            string path;
            lock (_gate) path = _filePath;

            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // ignore
        }

        return Task.CompletedTask;
    }

    private async Task SaveInternalAsync(string token, CancellationToken ct)
    {
        try
        {
            string path;
            lock (_gate) path = _filePath;

            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            var tmp = path + ".tmp";

            await using (var fs = File.Open(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var doc = new TokenDoc { Token = token };
                await JsonSerializer.SerializeAsync(fs, doc, JsonOpts, ct);
                await fs.FlushAsync(ct);
            }

            // best-effort atomic replace
            if (File.Exists(path))
                File.Delete(path);

            File.Move(tmp, path);
        }
        catch
        {
            // ignore (disk full, permissions, etc.)
        }
    }

    private sealed class TokenDoc
    {
        public string? Token { get; set; }
    }

    private static string GetAppDataDir(string appName)
    {
        // Windows: %LOCALAPPDATA%
        // macOS:   ~/Library/Application Support
        // Linux:   ~/.local/share
        var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(baseDir))
            baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        if (string.IsNullOrWhiteSpace(baseDir))
            baseDir = AppContext.BaseDirectory;

        return Path.Combine(baseDir, appName);
    }
}