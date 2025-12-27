using System.ComponentModel;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.Core.Abstractions.Playback;

public interface IPlaybackEngine : INotifyPropertyChanged
{
    TrackDto? Current { get; }
    bool IsPlaying { get; }
    int PositionSeconds { get; }
    int DurationSeconds { get; } 
    Exception? LastError { get; }
    
    Task PlayAsync(TrackDto track, CancellationToken ct = default);
    Task PauseAsync(CancellationToken ct = default);
    Task TogglePauseAsync(CancellationToken ct = default);
    Task SetCurrentAsync(TrackDto track, int positionSeconds);
    
    Task SeekAsync(int positionSeconds, CancellationToken ct = default);
    Task StopAsync(CancellationToken ct = default);

    // Raised when the current track changes (including SetCurrentAsync/PlayAsync)
    event EventHandler? TrackChanged;
    // Raised when playback state changes (Play/Pause/Stop)
    event EventHandler? PlaybackStateChanged;
    // Raised when position changes (tick/seek)
    event EventHandler<int>? PositionChanged;
    event EventHandler<Exception>? PlaybackFailed;
    event EventHandler? PlaybackEnded;

}