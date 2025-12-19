namespace JF91.Stupify.App.Core.DTOs.Playback;

public class PlaybackResumeDto
{
    public string DeviceId { get; set; } = "default";
    public int? TrackId { get; set; }
    public int PositionSeconds { get; set; }
    public bool IsPlaying { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}