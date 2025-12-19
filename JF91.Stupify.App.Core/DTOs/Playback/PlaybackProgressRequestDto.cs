using System.ComponentModel.DataAnnotations;

namespace JF91.Stupify.App.Core.DTOs.Playback;

public class PlaybackProgressRequestDto
{
    public int? TrackId { get; set; }

    [Range(0, int.MaxValue)]
    public int PositionSeconds { get; set; }

    public bool IsPlaying { get; set; }

    [MaxLength(128)]
    public string? DeviceId { get; set; }
}