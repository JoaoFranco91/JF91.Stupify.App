using JF91.Stupify.App.Core.DTOs.Playlist;
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.ViewModels;

public sealed class PlaylistRowViewModel : ViewModelBase
{
    private readonly AuthSession _session;
    public PlaylistDto Playlist { get; }

    public bool IsOwner => _session.CurrentUser != null && Playlist.OwnerUserId == _session.CurrentUser.Id;
    public bool IsNotOwner => !IsOwner;

    public PlaylistRowViewModel(AuthSession session, PlaylistDto playlist)
    {
        _session = session;
        Playlist = playlist;
    }
}
