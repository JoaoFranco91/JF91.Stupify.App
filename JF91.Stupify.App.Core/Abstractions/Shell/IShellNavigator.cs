namespace JF91.Stupify.App.Core.Abstractions.Shell;

public interface IShellNavigator
{
    Task OpenPlaylistDetailsAsync(int playlistId, string? token = null, CancellationToken ct = default);
    Task OpenTrackDetailsAsync(int trackId, CancellationToken ct = default);
    void CloseDetails();
}