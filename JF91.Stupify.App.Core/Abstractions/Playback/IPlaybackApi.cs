using JF91.Stupify.App.Core.DTOs.Playback;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Core.Abstractions.Playback;

public interface IPlaybackApi
{
    Task<ServiceResponse<bool>> ProgressAsync(PlaybackProgressRequestDto request, CancellationToken ct = default);

    Task<ServiceResponse<PlaybackResumeDto>> ResumeAsync(string? deviceId = null, CancellationToken ct = default);

    Task<ServiceResponse<List<PlaybackRecentItemDto>>> RecentAsync(PlaybackRecentRequestDto request, CancellationToken ct = default);
}