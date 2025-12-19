namespace JF91.Stupify.App.Core.Abstractions.Playlist;

public interface IPlaylistsRefreshBus
{
    event Func<Task>? RefreshRequested;
    Task RequestRefreshAsync();
}