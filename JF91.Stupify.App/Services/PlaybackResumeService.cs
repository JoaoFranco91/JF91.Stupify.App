using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Platform;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Track;
using JF91.Stupify.App.Core.DTOs.Playback;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.Services;

public sealed class PlaybackResumeService
{
    private readonly IPlaybackApi _playback;
    private readonly ITracksApi _tracks;
    private readonly IDeviceInfo _device;

    public PlaybackResumeService(IPlaybackApi playback, ITracksApi tracks, IDeviceInfo device)
    {
        _playback = playback;
        _tracks = tracks;
        _device = device;
    }

    public async Task<(TrackDto? Track, PlaybackResumeDto? Resume)> GetResumeAsync(CancellationToken ct = default)
    {
        var resumeResp = await _playback.ResumeAsync(_device.DeviceId, ct);
        if (!resumeResp.Success || resumeResp.Data is null) return (null, null);

        var resume = resumeResp.Data;
        if (resume.TrackId is null) return (null, resume);

        var trackResp = await _tracks.GetByIdAsync(resume.TrackId.Value, ct);
        if (!trackResp.Success || trackResp.Data is null) return (null, resume);

        return (trackResp.Data, resume);
    }
}