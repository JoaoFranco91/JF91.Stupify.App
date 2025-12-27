using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.ViewModels;

namespace JF91.Stupify.App.Services;

public sealed class PlayerSheetActions : IPlayerSheetActions
{
    private readonly AddToPlaylistOverlayViewModel _addToPlaylist;
    private readonly CreatePlaylistOverlayViewModel _createPlaylist;

    public PlayerSheetActions(
        AddToPlaylistOverlayViewModel addToPlaylist,
        CreatePlaylistOverlayViewModel createPlaylist)
    {
        _addToPlaylist = addToPlaylist;
        _createPlaylist = createPlaylist;
    }

    public Task OpenAddToPlaylistAsync(TrackDto track, CancellationToken ct = default)
        => _addToPlaylist.OpenAsModalAsync(track, ct);

    public Task OpenCreatePlaylistAsync(TrackDto track, CancellationToken ct = default)
        => _createPlaylist.OpenAsModalAsync(track);
}