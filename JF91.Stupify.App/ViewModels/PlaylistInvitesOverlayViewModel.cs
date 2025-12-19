using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.DTOs.Playlist;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class PlaylistInvitesOverlayViewModel : ViewModelBase
{
    private readonly IPlaylistsApi _playlists;
    private readonly IPlaylistsRefreshBus _bus;

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string? _error;

    public ObservableCollection<PlaylistInviteDto> Items { get; } = new();

    public PlaylistInvitesOverlayViewModel(IPlaylistsApi playlists, IPlaylistsRefreshBus bus)
    {
        _playlists = playlists;
        _bus = bus;
    }

    public async Task OpenAsync(CancellationToken ct = default)
    {
        Error = null;
        IsOpen = true;
        await RefreshAsync(ct);
    }

    [RelayCommand]
    public void Close()
    {
        // Requirement: close only manually -> OK (we only close here)
        IsOpen = false;
        Error = null;
    }

    [RelayCommand]
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;

        Error = null;
        IsBusy = true;

        try
        {
            var resp = await _playlists.GetMyInvitesAsync(ct);
            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                Items.Clear();
                return;
            }

            Items.Clear();
            foreach (var x in resp.Data)
                Items.Add(x);
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    public async Task AcceptAsync(PlaylistInviteDto invite, CancellationToken ct = default)
        => await ReplyAsync(invite, accept: true, ct);

    [RelayCommand]
    public async Task DeclineAsync(PlaylistInviteDto invite, CancellationToken ct = default)
        => await ReplyAsync(invite, accept: false, ct);

    private async Task ReplyAsync(PlaylistInviteDto invite, bool accept, CancellationToken ct)
    {
        if (IsBusy) return;

        Error = null;
        IsBusy = true;

        try
        {
            var resp = await _playlists.ReplyInviteAsync(new RespondPlaylistInviteRequestDto
            {
                InviteId = invite.InviteId,
                Accept = accept
            }, ct);

            if (!resp.Success)
            {
                Error = resp.Message;
                return;
            }

            // Decline: remove from list
            // Accept: remove from list + request playlists refresh so joined playlist appears
            Items.Remove(invite);

            if (accept)
                await _bus.RequestRefreshAsync();
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }
}