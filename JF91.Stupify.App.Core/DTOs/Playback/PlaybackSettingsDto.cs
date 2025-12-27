using JF91.Stupify.App.Core.Enums;

namespace JF91.Stupify.App.Core.DTOs.Playback;

public sealed class PlaybackSettingsDto
{
    public bool ShuffleEnabled { get; init; }
    public RepeatMode RepeatMode { get; init; } = RepeatMode.Off;
}
