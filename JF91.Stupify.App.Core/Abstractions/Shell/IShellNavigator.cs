namespace JF91.Stupify.App.Core.Abstractions.Shell;

public interface IShellNavigator
{
    Task OpenPlaylistDetailsAsync(int playlistId, string? token = null, CancellationToken ct = default);
    Task OpenTrackDetailsAsync(int trackId, CancellationToken ct = default);
    Task OpenInvitesAsync(CancellationToken ct = default);
    Task OpenCreatePlaylistAsync(CancellationToken ct = default);
    void CloseCreatePlaylist();
    void CloseDetails();
}