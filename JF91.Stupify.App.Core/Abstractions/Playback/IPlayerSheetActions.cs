using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.Core.Abstractions.Playback;

public interface IPlayerSheetActions
{
    Task OpenAddToPlaylistAsync(TrackDto track, CancellationToken ct = default);
    Task OpenCreatePlaylistAsync(TrackDto track, CancellationToken ct = default);
}
