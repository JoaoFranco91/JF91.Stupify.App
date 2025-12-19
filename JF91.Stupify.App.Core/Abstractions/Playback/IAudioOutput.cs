namespace JF91.Stupify.App.Core.Abstractions.Playback;

public interface IAudioOutput : IDisposable
{
    bool IsPlaying { get; }
    int PositionSeconds { get; }
    int DurationSeconds { get; } // 0 if unknown yet

    event EventHandler? PlaybackEnded;

    Task LoadAsync(string url, string? bearerToken, int startPositionSeconds = 0, CancellationToken ct = default);
    Task PlayAsync(CancellationToken ct = default);
    Task PauseAsync(CancellationToken ct = default);
    Task SeekAsync(int positionSeconds, CancellationToken ct = default);
    Task StopAsync(CancellationToken ct = default);
}