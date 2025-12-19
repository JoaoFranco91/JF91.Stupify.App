using JF91.Stupify.App.Core.DTOs.Playback;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.Models;

public sealed class ResumeState
{
    public TrackDto Track { get; }
    public PlaybackResumeDto Resume { get; }

    public ResumeState(TrackDto track, PlaybackResumeDto resume)
    {
        Track = track;
        Resume = resume;
    }
}