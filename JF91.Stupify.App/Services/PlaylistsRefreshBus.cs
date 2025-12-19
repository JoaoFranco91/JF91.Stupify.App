using System;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Playlist;

namespace JF91.Stupify.App.Services;

public sealed class PlaylistsRefreshBus : IPlaylistsRefreshBus
{
    public event Func<Task>? RefreshRequested;

    public Task RequestRefreshAsync()
        => RefreshRequested?.Invoke() ?? Task.CompletedTask;
}
