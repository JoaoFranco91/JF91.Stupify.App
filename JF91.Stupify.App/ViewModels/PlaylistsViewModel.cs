using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.Abstractions.Track;
using JF91.Stupify.App.Core.DTOs.Playlist;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Services;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class PlaylistsViewModel : ViewModelBase
{
    private readonly AuthSession _session;
    private readonly IPlaylistsApi _playlists;
    private readonly Func<PlaylistDetailsViewModel> _detailsFactory;
    private readonly ITracksApi _tracks;
    private readonly IPlaybackQueue _queue;
    private readonly INavigationService _nav;
    private readonly IPlayerViewModelFactory _playerFactory;
    private readonly IPlaylistsRefreshBus _refreshBus;
    private readonly IMyPlaylistsState _myPlaylistsState;

    public ObservableCollection<PlaylistDto> Items { get; } = new();
    
    private readonly PlaylistInvitesOverlayViewModel _invites;
    public PlaylistInvitesOverlayViewModel Invites => _invites;


    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string? _error;
    
    // Details mode
    [ObservableProperty] private bool _isDetailsOpen;
    [ObservableProperty] private PlaylistDetailsViewModel? _details;
    
    [ObservableProperty] private bool _showPublicOnly; // filter
    [ObservableProperty] private string _newName = "";
    [ObservableProperty] private string _newDescription = "";
    [ObservableProperty] private int _inviteCount;
    [ObservableProperty] private bool _newIsPublic;
    
    private bool _loadedOnce;
    
    public bool ShowList => !IsDetailsOpen;
    public bool ShowDetails => IsDetailsOpen;
    public object CurrentContent => IsDetailsOpen && Details is not null ? Details : this;
    public string InvitesButtonText => InviteCount > 0 ? $"Invites ({InviteCount})" : "Invites";

    public PlaylistsViewModel(
        AuthSession session,
        IPlaylistsApi playlists,
        ITracksApi tracks,
        IPlaybackQueue queue,
        INavigationService nav,
        IPlayerViewModelFactory playerFactory,
        IServiceProvider sp,
        IPlaylistsRefreshBus  refreshBus,
        IMyPlaylistsState  myPlaylistsState,
        PlaylistInvitesOverlayViewModel invites)
    {
        _session = session;
        _playlists = playlists;
        _tracks = tracks;
        _queue = queue;
        _nav = nav;
        _playerFactory = playerFactory;
        _detailsFactory = () => sp.GetRequiredService<PlaylistDetailsViewModel>();
        
        _refreshBus = refreshBus;
        _myPlaylistsState = myPlaylistsState;
        _refreshBus.RefreshRequested += OnRefreshRequestedAsync;
        _invites = invites;
    }
    
    public async Task EnsureLoadedAsync(CancellationToken ct = default)
    {
        if (_loadedOnce) return;
        _loadedOnce = true;
        await LoadAsync(ct);
    }

    [RelayCommand]
    public async Task LoadAsync(CancellationToken ct = default)
    {
        if (IsLoading) return;
        
        Error = null;
        IsLoading = true;

        try
        {
            var resp = await _playlists.MyAsync(ct);
            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                Items.Clear();
                return;
            }
            
            var myUserId = _session.CurrentUser?.Id ?? 0;

            Items.Clear();
            foreach (var p in resp.Data)
            {
                p.IsOwnedByMe = (myUserId != 0 && p.OwnerUserId == myUserId);
                p.IsJoined = !p.IsOwnedByMe;
                ApplyOwnershipFlags(p);
                Items.Add(p);
            }
            
            _myPlaylistsState.Set(Items.Select(p => p.Id));
            
            var invites = await _playlists.GetMyInvitesAsync(ct);
            InviteCount = (invites.Success && invites.Data != null) ? invites.Data.Count : 0;
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsLoading = false; }
    }
    
    [RelayCommand]
    private async Task OpenAsync(PlaylistDto playlist, CancellationToken ct = default)
    {
        Error = null;

        try
        {
            var vm = _detailsFactory();
            await vm.LoadAsync(playlist.Id, ct);

            Details = vm;
            IsDetailsOpen = true;
            
            OnPropertyChanged(nameof(CurrentContent));
        }
        catch (Exception ex) { Error = ex.Message; }
    }

    [RelayCommand]
    private void BackToList()
    {
        IsDetailsOpen = false;
        Details = null;
        
        OnPropertyChanged(nameof(CurrentContent));
    }

    [RelayCommand]
    public async Task PlayPlaylistAsync(PlaylistDto playlist, CancellationToken ct = default)
    {
        Error = null;

        var pl = await _playlists.GetByIdAsync(playlist.Id, ct);
        if (!pl.Success || pl.Data?.TrackIds is null || pl.Data.TrackIds.Count == 0)
        {
            Error = pl.Message;
            return;
        }

        var tracks = new List<TrackDto>();
        foreach (var id in pl.Data.TrackIds)
        {
            var tr = await _tracks.GetByIdAsync(id, ct);
            if (tr.Success && tr.Data is not null)
                tracks.Add(tr.Data);
        }

        if (tracks.Count == 0)
        {
            Error = "Playlist has no playable tracks.";
            return;
        }

        await _queue.PlayQueueAsync(tracks, 0, ct);
        _nav.NavigateTo(_playerFactory.Create(tracks[0]));
    }
    
    [RelayCommand]
    private async Task CreateAsync(CancellationToken ct = default)
    {
        Error = null;
        try
        {
            if (string.IsNullOrWhiteSpace(NewName))
            {
                Error = "Name is required.";
                return;
            }

            var resp = await _playlists.CreateAsync(new PlaylistCreateRequestDto
            {
                Name = NewName.Trim(),
                Description = string.IsNullOrWhiteSpace(NewDescription) ? null : NewDescription.Trim(),
                IsPublic = NewIsPublic
            }, ct);

            if (!resp.Success || resp.Data is null) { Error = resp.Message; return; }

            NewName = "";
            NewDescription = "";
            NewIsPublic = false;

            await LoadAsync(ct);
        }
        catch (Exception ex) { Error = ex.Message; }
    }

    [RelayCommand]
    private async Task DeleteAsync(PlaylistDto playlist, CancellationToken ct = default)
    {
        Error = null;
        try
        {
            var resp = await _playlists.DeleteAsync(playlist.Id, ct);
            if (!resp.Success) { Error = resp.Message; return; }
            await LoadAsync(ct);
        }
        catch (Exception ex) { Error = ex.Message; }
    }
    
    partial void OnIsDetailsOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowList));
        OnPropertyChanged(nameof(ShowDetails));
        OnPropertyChanged(nameof(CurrentContent));
    }
    
    public IEnumerable<PlaylistDto> FilteredItems =>
        ShowPublicOnly ? Items.Where(x => x.IsPublic) : Items;

    partial void OnShowPublicOnlyChanged(bool value)
        => OnPropertyChanged(nameof(FilteredItems));
    
    private Task OnRefreshRequestedAsync()
    {
        // fire and forget safe (but keep errors swallowed)
        return Dispatcher.UIThread.InvokeAsync(async () =>
        {
            try { await LoadAsync(); }
            catch { /* ignore */ }
        });
    }
    
    [RelayCommand]
    private async Task OpenInvitesAsync(CancellationToken ct = default)
    {
        await _invites.OpenAsync(ct);
    }
    
    [RelayCommand]
    private async Task LeaveAsync(PlaylistDto playlist, CancellationToken ct = default)
    {
        Error = null;

        try
        {
            var resp = await _playlists.LeaveAsync(new LeavePlaylistRequestDto
            {
                PlaylistId = playlist.Id
            }, ct);

            if (!resp.Success)
            {
                Error = resp.Message;
                return;
            }

            // remove from list immediately
            Items.Remove(playlist);
        }
        catch (Exception ex) { Error = ex.Message; }
    }
    
    partial void OnInviteCountChanged(int value) => OnPropertyChanged(nameof(InvitesButtonText));
    
    public bool IsOwner(PlaylistDto p) => _session.CurrentUser != null && p.OwnerUserId == _session.CurrentUser.Id;
    
    public bool IsNotOwner(PlaylistDto p) => !IsOwner(p);
    
    private void ApplyOwnershipFlags(PlaylistDto p)
    {
        var myUserId = _session.CurrentUser?.Id ?? 0;
        p.IsOwnedByMe = (myUserId != 0 && p.OwnerUserId == myUserId);
        p.IsJoined = !p.IsOwnedByMe;
    }
}
