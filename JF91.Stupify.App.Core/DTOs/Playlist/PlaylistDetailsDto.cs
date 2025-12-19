namespace JF91.Stupify.App.Core.DTOs.Playlist;

public sealed class PlaylistDetailsDto : PlaylistDto
{
    public IReadOnlyCollection<int> TrackIds { get; set; }
    public IReadOnlyCollection<PlaylistMemberDto> Members { get; set; }
}