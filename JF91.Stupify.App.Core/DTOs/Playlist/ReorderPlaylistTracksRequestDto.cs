namespace JF91.Stupify.App.Core.DTOs.Playlist;

public class ReorderPlaylistTracksRequestDto
{
    public List<int> OrderedTrackIds { get; set; } = new();
}