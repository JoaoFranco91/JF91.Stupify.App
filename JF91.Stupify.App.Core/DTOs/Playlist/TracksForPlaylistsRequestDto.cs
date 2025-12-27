namespace JF91.Stupify.App.Core.DTOs.Playlist;

public class TracksForPlaylistsRequestDto
{
    public IReadOnlyCollection<int> PlaylistIds { get; set; }
}