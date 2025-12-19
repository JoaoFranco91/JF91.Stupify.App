namespace JF91.Stupify.App.Core.DTOs.Playback;

public class PlaybackRecentItemDto
{
    public int TrackId { get; set; }
    public DateTimeOffset PlayedAt { get; set; }
    public int PositionSeconds { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string Album { get; set; } = string.Empty;
    public int DurationSeconds { get; set; }
}