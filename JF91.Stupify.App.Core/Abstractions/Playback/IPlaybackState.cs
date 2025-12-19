using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.Core.Abstractions.Playback;

public interface IPlaybackState
{
    TrackDto? Current { get; }
    bool IsPlaying { get; }
    int PositionSeconds { get; }
}