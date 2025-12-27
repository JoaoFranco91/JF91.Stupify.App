namespace JF91.Stupify.App.Core.Abstractions.Playlist;

public interface IMyPlaylistsState
{
    IReadOnlyList<int> PlaylistIds { get; }
    void Set(IEnumerable<int> ids);
}