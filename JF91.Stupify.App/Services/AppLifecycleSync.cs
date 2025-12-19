using System.Threading;
using System.Threading.Tasks;

namespace JF91.Stupify.App.Services;

public sealed class AppLifecycleSync
{
    private readonly PlaybackReporter _reporter;

    public AppLifecycleSync(PlaybackReporter reporter)
    {
        _reporter = reporter;
    }

    public void OnForeground()
    {
        // safe to call multiple times
        _reporter.Start();
    }

    public async Task OnBackgroundAsync(CancellationToken ct = default)
    {
        // Flush progress before the OS suspends us
        await _reporter.FlushAsync(ct);

        // Optional: stop heartbeat while backgrounded
        _reporter.Stop();
    }
}