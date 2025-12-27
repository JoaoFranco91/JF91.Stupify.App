namespace JF91.Stupify.App.Core.Abstractions.Playlist;

public interface IPlaylistTrackMembership
{
    event EventHandler? Changed;

    bool ContainsTrack(int trackId);

    Task RefreshAsync(IEnumerable<int> playlistIds, CancellationToken ct = default);
    
    void MarkTrackAdded(int trackId);
}
