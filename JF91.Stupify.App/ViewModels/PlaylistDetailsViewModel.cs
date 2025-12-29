using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Favorite;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Core.Abstractions.Shell;
using JF91.Stupify.App.Core.Abstractions.Track;
using JF91.Stupify.App.Core.DTOs.Playlist;
using JF91.Stupify.App.Core.DTOs.Playlist.Sharing;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Models;
using JF91.Stupify.App.Infrastructure.Sharing;
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class PlaylistDetailsViewModel : ViewModelBase
{
    private readonly AuthSession _session;
    private readonly IPlaylistsApi _playlists;
    private readonly IPlaylistsRefreshBus _refreshBus;
    private readonly ITracksApi _tracks;
    private readonly IFavoritesApi _favorites;
    private readonly IPlaybackEngine _player;
    private readonly IPlaybackQueue _queue;
    private readonly IMyPlaylistsState _myPlaylistsState;
    private readonly IPlaylistTrackMembership _playlistTrackMembership;
    private readonly INavigationService _nav;
    private readonly IPlayerViewModelFactory _playerFactory;
    
    private readonly TrackSearchOverlayViewModel _search;
    public TrackSearchOverlayViewModel Search => _search;
    
    private readonly PlaylistMembersOverlayViewModel _members;
    private readonly IShareService _share;
    public PlaylistMembersOverlayViewModel Members => _members;
    
    public PlaylistDetailsNav? Nav { get; private set; }

    [ObservableProperty] private bool _canManage;
    [ObservableProperty] private bool _isPublic;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string? _error;
    [ObservableProperty] private PlaylistDetailsDto? _playlist;
    [ObservableProperty] private string _addTrackIdText = "";

    public Action? RequestClose { get; set; }
    public ObservableCollection<TrackRowViewModel> Tracks { get; } = new();
    public bool CanEdit => CanManage;
    public string PermissionBadge => CanEdit ? "Manager" : "Read-only";
    public double PermissionBadgeOpacity => CanEdit ? 1.0 : 0.8;

    public PlaylistDetailsViewModel(
        AuthSession session,
        IPlaylistsApi playlists,
        IPlaylistsRefreshBus refreshBus,
        ITracksApi tracks,
        IFavoritesApi favorites,
        IPlaybackEngine player,
        IPlaybackQueue queue,
        IMyPlaylistsState  myPlaylistsState,
        IPlaylistTrackMembership playlistTrackMembership,
        INavigationService nav,
        IPlayerViewModelFactory playerFactory,
        TrackSearchOverlayViewModel search,
        PlaylistMembersOverlayViewModel members,
        IShareService share)
    {
        _session = session;
        _playlists = playlists;
        _refreshBus = refreshBus;
        _tracks = tracks;
        _favorites = favorites;
        _player = player;
        _queue = queue;
        _myPlaylistsState = myPlaylistsState;
        _playlistTrackMembership = playlistTrackMembership;
        _nav = nav;
        _playerFactory = playerFactory;
        _search = search;
        _members = members;
        _share = share;
    }
    
    public async Task InitializeAsync(PlaylistDetailsNav nav, CancellationToken ct = default)
    {
        Nav = nav;

        // ✅ If link contains a token, attempt to join first.
        // This should be idempotent on backend (already member => success).
        if (!string.IsNullOrWhiteSpace(nav.Token))
        {
            try
            {
                var join = await _playlists.JoinByTokenAsync(
                    nav.PlaylistId,
                    new SharePlaylistRequestDto { JoinToken = nav.Token! },
                    ct
                );

                // If join fails, we can still try to load.
                // For private playlists, load will likely fail and show error.
                if (!join.Success)
                {
                    // Optional: show a message, but don't block navigation
                    Error = join.Message;
                }
            }
            catch (Exception ex)
            {
                // Optional: show a message, but still try load
                Error = ex.Message;
            }
        }

        await LoadAsync(nav.PlaylistId, ct);
    }

    public async Task LoadAsync(int playlistId, CancellationToken ct = default)
    {
        Error = null;
        IsLoading = true;

        try
        {
            Tracks.Clear();

            var pl = await _playlists.GetByIdAsync(playlistId, ct);
            if (!pl.Success || pl.Data is null)
            {
                Error = pl.Message;
                Playlist = null;
                return;
            }

            Playlist = pl.Data;
            var thisMember = Playlist.Members.FirstOrDefault(
                x => x.Email == _session.CurrentUser.Email
            );
            
            IsPublic = Playlist.IsPublic;
            CanManage = thisMember?.CanManage ?? false;

            // fetch track details (sequential for now; optimize later)
            foreach (var id in pl.Data.TrackIds)
            {
                var tr = await _tracks.GetByIdAsync(id, ct);
                if (tr.Success && tr.Data is not null)
                {
                    var row = new TrackRowViewModel(tr.Data, _favorites, _player, _queue, _playlistTrackMembership);
                    Tracks.Add(row);
                    _ = row.LoadFavoriteAsync(ct);
                }
            }
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task PlayAllAsync(CancellationToken ct = default)
    {
        if (Tracks.Count == 0) return;

        var list = Tracks.Select(x => x.Track).ToList();
        await _queue.PlayQueueAsync(list, 0, ct);

        _nav.NavigateTo(_playerFactory.Create(list[0]));
    }

    [RelayCommand]
    private async Task PlayFromAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        var list = Tracks.Select(x => x.Track).ToList();
        var idx = list.FindIndex(t => t.Id == row.Track.Id);
        if (idx < 0) idx = 0;

        await _queue.PlayQueueAsync(list, idx, ct);
        _nav.NavigateTo(_playerFactory.Create(list[idx]));
    }

    [RelayCommand]
    private async Task RemoveAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        if (Playlist is null) return;
        if (!CanManage) return;

        Error = null;
        
        var idx = Tracks.IndexOf(row);
        if (idx < 0) return;

        Tracks.RemoveAt(idx);

        try
        {
            var resp = await _playlists.RemoveTrackAsync(Playlist.Id, row.Track.Id, ct);
            if (!resp.Success)
            {
                // rollback
                Tracks.Insert(idx, row);
                Error = resp.Message;
                return;
            }

            await SaveOrderAsync(ct);
            await _refreshBus.RequestRefreshAsync();
            await _playlistTrackMembership.RefreshAsync(_myPlaylistsState.PlaylistIds, ct);
        }
        catch (Exception ex)
        {
            Tracks.Insert(idx, row);
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private async Task MoveUpAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        if (!CanManage) return;
        
        var i = Tracks.IndexOf(row);
        if (i <= 0) return;

        Tracks.Move(i, i - 1);
        await SaveOrderAsync(ct);
    }

    [RelayCommand]
    private async Task MoveDownAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        if (!CanManage) return;
        
        var i = Tracks.IndexOf(row);
        if (i < 0 || i >= Tracks.Count - 1) return;

        Tracks.Move(i, i + 1);
        await SaveOrderAsync(ct);
    }

    [RelayCommand]
    private async Task AddTrackAsync(CancellationToken ct = default)
    {
        if (Playlist is null) return;
        if (!CanManage) return;

        Error = null;

        if (!int.TryParse(AddTrackIdText?.Trim(), out var trackId) || trackId <= 0)
        {
            Error = "Enter a valid Track ID.";
            return;
        }

        try
        {
            var resp = await _playlists.AddTrackAsync(Playlist.Id, trackId, ct);
            if (!resp.Success)
            {
                Error = resp.Message;
                return;
            }

            // fetch track details and append
            var tr = await _tracks.GetByIdAsync(trackId, ct);
            if (!tr.Success || tr.Data is null)
            {
                Error = tr.Message;
                return;
            }

            var row = new TrackRowViewModel(tr.Data, _favorites, _player, _queue, _playlistTrackMembership) { IsFavorite = false };
            Tracks.Add(row);
            _ = row.LoadFavoriteAsync(ct);

            AddTrackIdText = "";
            await SaveOrderAsync(ct);
            await _refreshBus.RequestRefreshAsync();
            await _playlistTrackMembership.RefreshAsync(_myPlaylistsState.PlaylistIds, ct);
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }
    
    [RelayCommand]
    private async Task TogglePublicAsync(CancellationToken ct = default)
    {
        if (Playlist is null) return;
        if (!CanManage) return;

        Error = null;

        try
        {
            var updated = await _playlists.UpdateAsync(new PlaylistUpdateRequestDto
            {
                Id = Playlist.Id,
                Name = Playlist.Name,
                Description = Playlist.Description,
                IsPublic = !Playlist.IsPublic
            }, ct);

            if (!updated.Success || updated.Data is null)
            {
                Error = updated.Message;
                return;
            }

            // keep details screen updated
            Playlist.IsPublic = updated.Data.IsPublic;
            IsPublic = Playlist.IsPublic;

            // refresh playlists list (so it reflects new public/private)
            await _refreshBus.RequestRefreshAsync();
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }


    private async Task SaveOrderAsync(CancellationToken ct)
    {
        if (Playlist is null) return;
        if (!CanManage) return;

        var orderedIds = Tracks.Select(x => x.Track.Id).ToList();
        var resp = await _playlists.ReorderAsync(Playlist.Id, orderedIds, ct);
        if (!resp.Success)
            Error = resp.Message;
    }
    
    [RelayCommand]
    private void OpenTrackSearch() => _search.Open();
    
    [RelayCommand]
    private async Task AddSelectedTrackAsync(TrackDto track, CancellationToken ct = default)
    {
        if (Playlist.Id <= 0) return;
        if (!CanManage) return;

        Error = null;
        
        if (Tracks.Any(x => x.Track.Id == track.Id))
        {
            Error = "Track already in playlist.";
            return;
        }
        
        var optimisticRow = new TrackRowViewModel(track, _favorites, _player, _queue, _playlistTrackMembership);
        Tracks.Add(optimisticRow);
        _ = optimisticRow.LoadFavoriteAsync(ct);

        try
        {
            var resp = await _playlists.AddTrackAsync
            (
                Playlist.Id,
                track.Id,
                ct
            );
            if (!resp.Success)
            {
                // rollback
                Tracks.Remove(optimisticRow);
                Error = resp.Message;
                return;
            }

            await SaveOrderAsync(ct);
            await _refreshBus.RequestRefreshAsync();
            await _playlistTrackMembership.RefreshAsync(_myPlaylistsState.PlaylistIds, ct);
            _search.CloseOverlay();
        }
        catch (Exception ex)
        {
            Tracks.Remove(optimisticRow);
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private async Task OpenMembersAsync(CancellationToken ct = default)
    {
        if (Playlist is null) return;
        await _members.OpenAsync(Playlist.Id, ct);
    }
    
    partial void OnCanManageChanged(bool value)
    {
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(PermissionBadge));
        OnPropertyChanged(nameof(PermissionBadgeOpacity));
    }
    
    [RelayCommand]
    private async Task SharePlaylistAsync(CancellationToken ct = default)
    {
        if (Playlist is null) return;

        Error = null;

        // Public playlist: no token required
        if (Playlist.IsPublic)
        {
            var link = ShareLinkBuilder.Playlist(Playlist.Id);
            await _share.ShareTextAsync(link, title: $"Share {Playlist.Name}", ct);
            return;
        }

        // Private playlist: request token from backend
        var tokenResp = await _playlists.CreateShareTokenAsync(Playlist.Id, ct);
        if (!tokenResp.Success || tokenResp.Data is null || string.IsNullOrWhiteSpace(tokenResp.Data.JoinToken))
        {
            Error = tokenResp.Message ?? "Failed to create share link.";
            return;
        }

        var privateLink = ShareLinkBuilder.Playlist(Playlist.Id, tokenResp.Data.JoinToken);
        await _share.ShareTextAsync(privateLink, title: $"Share {Playlist.Name}", ct);
    }

    [RelayCommand]
    private void Back() => RequestClose?.Invoke();
}