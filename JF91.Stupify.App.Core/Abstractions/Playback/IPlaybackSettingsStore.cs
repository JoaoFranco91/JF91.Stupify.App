using JF91.Stupify.App.Core.DTOs.Playback;

namespace JF91.Stupify.App.Core.Abstractions.Playback;

public interface IPlaybackSettingsStore
{
    Task<PlaybackSettingsDto> GetAsync(CancellationToken ct = default);
    Task SaveAsync(PlaybackSettingsDto settings, CancellationToken ct = default);
}
