using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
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
    private readonly IFavoritesRefreshBus _favoritesBus;
    private readonly INavigationService _nav;
    private readonly IPlayerViewModelFactory _playerFactory;
    
    public IPlaybackEngine Player => _player;
    
    private readonly TrackSearchOverlayViewModel _search;
    public TrackSearchOverlayViewModel Search => _search;
    
    private readonly PlaylistMembersOverlayViewModel _members;
    private readonly IShareService _share;
    public PlaylistMembersOverlayViewModel Members => _members;
    
    public PlaylistDetailsNav? Nav { get; private set; }

    [ObservableProperty] private bool _canManage;
    [ObservableProperty] private bool _isPublic;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _isTracksLoadingMore;
    [ObservableProperty] private string? _error;
    [ObservableProperty] private string? _searchQuery;
    [ObservableProperty] private PlaylistDetailsDto? _playlist;

    public Action? RequestClose { get; set; }
    public ObservableCollection<TrackRowViewModel> Tracks { get; } = new();
    public ObservableCollection<TrackRowViewModel> FilteredTracksView { get; } = new(); // ✅ UI binds here
    
    public bool CanEdit => CanManage;
    // public string PermissionBadge => CanEdit ? "Manager" : "Read-only";
    // public double PermissionBadgeOpacity => CanEdit ? 1.0 : 0.8;
    
    public IEnumerable<TrackRowViewModel> FilteredTracks
    {
        get
        {
            var q = Tracks.AsEnumerable();
            var s = SearchQuery?.Trim();

            if (!string.IsNullOrWhiteSpace(s))
            {
                q = q.Where(r =>
                    (!string.IsNullOrWhiteSpace(r.Track.Title) &&
                     r.Track.Title.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(r.Track.Artist) &&
                     r.Track.Artist.Contains(s, StringComparison.OrdinalIgnoreCase))
                );
            }

            return q;
        }
    }
    
    public string PublicToggleMenuText => IsPublic ? "Make private" : "Make public";
    
    public int PlaylistTracksVersion => Tracks.Count; // simple “version”
    
    // tracks paging state
    private int _tracksPage = 1;
    private const int _tracksPageSize = 50;
    private bool _tracksHasMore = true;
    private CancellationTokenSource? _tracksLoadCts;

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
        IFavoritesRefreshBus favoritesBus,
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
        _favoritesBus = favoritesBus;
        _nav = nav;
        _playerFactory = playerFactory;
        _search = search;
        _members = members;
        _share = share;
        
        _favoritesBus.FavoriteChanged += OnFavoriteChanged;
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

    public async Task ReloadAsync
    (
        CancellationToken ct = default
    )
    {
        if (Playlist is not null)
        {
            await LoadAsync
            (
                Playlist.Id
            );
        }
    }

    public async Task LoadAsync(int playlistId, CancellationToken ct = default)
    {
        Error = null;
        IsLoading = true;

        _tracksLoadCts?.Cancel();
        _tracksLoadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _tracksLoadCts.Token);

        try
        {
            foreach (var old in Tracks)
                old.Dispose();

            Tracks.Clear();
            FilteredTracksView.Clear();
            SearchQuery = "";

            // reset paging
            _tracksPage = 1;
            _tracksHasMore = true;
            IsTracksLoadingMore = false;

            // 1st request: playlist details
            var pl = await _playlists.GetByIdAsync(playlistId, linked.Token);
            if (!pl.Success || pl.Data is null)
            {
                Error = pl.Message;
                Playlist = null;
                return;
            }

            Playlist = pl.Data;

            var thisMember = Playlist.Members?.FirstOrDefault(
                x => x.Email == _session.CurrentUser.Email
            );

            IsPublic = Playlist.IsPublic;
            CanManage = thisMember?.CanManage ?? false;

            // 2nd request: tracks page 1
            var tracksResp = await _playlists.TracksAsync(
                BuildTracksListRequest(page: 1),
                linked.Token
            );

            if (!tracksResp.Success || tracksResp.Data is null)
            {
                Error = tracksResp.Message;
                _tracksHasMore = false;
                RebuildFilteredTracksView();
                return;
            }

            foreach (var track in tracksResp.Data)
            {
                var row = new TrackRowViewModel(
                    track,
                    _favorites,
                    _player,
                    _queue,
                    _playlistTrackMembership,
                    _favoritesBus
                );

                Tracks.Add(row);
                _ = row.LoadFavoriteAsync(linked.Token);
            }

            _tracksPage = 1;
            _tracksHasMore = tracksResp.Data.Count >= _tracksPageSize;

            RebuildFilteredTracksView();
        }
        catch (OperationCanceledException)
        {
            // ignore
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            RebuildFilteredTracksView();
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task LoadMoreTracksAsync(CancellationToken ct = default)
    {
        if (Playlist is null) return;
        if (IsLoading) return;
        if (IsTracksLoadingMore) return;
        if (!_tracksHasMore) return;

        Error = null;
        IsTracksLoadingMore = true;

        _tracksLoadCts?.Cancel();
        _tracksLoadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _tracksLoadCts.Token);

        try
        {
            var nextPage = _tracksPage + 1;

            var resp = await _playlists.TracksAsync(
                BuildTracksListRequest(page: nextPage),
                linked.Token
            );

            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                return;
            }

            if (resp.Data.Count == 0)
            {
                _tracksHasMore = false;
                return;
            }

            foreach (var track in resp.Data)
            {
                // defensive: avoid duplicates if backend returns overlaps
                if (Tracks.Any(x => x.Track.Id == track.Id))
                    continue;

                var row = new TrackRowViewModel(
                    track,
                    _favorites,
                    _player,
                    _queue,
                    _playlistTrackMembership,
                    _favoritesBus
                );

                Tracks.Add(row);
                _ = row.LoadFavoriteAsync(linked.Token);
            }

            _tracksPage = nextPage;
            _tracksHasMore = resp.Data.Count >= _tracksPageSize;

            RebuildFilteredTracksView();
        }
        catch (OperationCanceledException)
        {
            // ignore
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
        finally
        {
            IsTracksLoadingMore = false;
        }
    }
    
    private PlaylistTracksListRequestDto BuildTracksListRequest(int page) => new()
    {
        PlaylistId = Playlist?.Id ?? 0,
        Page = page,
        PageSize = _tracksPageSize
    };

    [RelayCommand]
    private async Task PlayAllAsync(CancellationToken ct = default)
    {
        var list = FilteredTracks.Select(x => x.Track).ToList();
        if (list.Count == 0) return;

        await _queue.PlayQueueAsync(list, 0, ct);
    }

    [RelayCommand]
    private async Task PlayFromAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        if (row is null) return;

        // ✅ Play from what user is currently seeing (filtered)
        var list = FilteredTracks.Select(x => x.Track).ToList();
        if (list.Count == 0) return;

        var idx = list.FindIndex(t => t.Id == row.Track.Id);
        if (idx < 0) idx = 0;

        await _queue.PlayQueueAsync(list, idx, ct);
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
        RebuildFilteredTracksView();

        try
        {
            var resp = await _playlists.RemoveTrackAsync(Playlist.Id, row.Track.Id, ct);
            if (!resp.Success)
            {
                Tracks.Insert(idx, row);
                RebuildFilteredTracksView();
                Error = resp.Message;
                return;
            }

            row.Dispose();
            await SaveOrderAsync(ct);
            await _refreshBus.RequestRefreshAsync();
            await _playlistTrackMembership.RefreshAsync(_myPlaylistsState.PlaylistIds, ct);
        }
        catch (Exception ex)
        {
            Tracks.Insert(idx, row);
            RebuildFilteredTracksView();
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
        RebuildFilteredTracksView();
        await SaveOrderAsync(ct);
    }

    [RelayCommand]
    private async Task MoveDownAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        if (!CanManage) return;

        var i = Tracks.IndexOf(row);
        if (i < 0 || i >= Tracks.Count - 1) return;

        Tracks.Move(i, i + 1);
        RebuildFilteredTracksView();
        await SaveOrderAsync(ct);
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

            Playlist.IsPublic = updated.Data.IsPublic;
            IsPublic = Playlist.IsPublic;
            
            OnPropertyChanged(nameof(PublicToggleMenuText));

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
        if (Playlist is null || Playlist.Id <= 0) return;
        if (!CanManage) return;

        Error = null;

        if (Tracks.Any(x => x.Track.Id == track.Id))
        {
            Error = "Track already in playlist.";
            return;
        }

        var optimisticRow = new TrackRowViewModel(
            track,
            _favorites,
            _player,
            _queue,
            _playlistTrackMembership,
            _favoritesBus);

        Tracks.Add(optimisticRow);
        RebuildFilteredTracksView();
        _ = optimisticRow.LoadFavoriteAsync(ct);

        try
        {
            var resp = await _playlists.AddTrackAsync(Playlist.Id, track.Id, ct);
            if (!resp.Success)
            {
                Tracks.Remove(optimisticRow);
                optimisticRow.Dispose();
                RebuildFilteredTracksView();
                Error = resp.Message;
                return;
            }
            
            OnPropertyChanged(nameof(PlaylistTracksVersion));

            await SaveOrderAsync(ct);
            await _refreshBus.RequestRefreshAsync();
            await _playlistTrackMembership.RefreshAsync(_myPlaylistsState.PlaylistIds, ct);
        }
        catch (Exception ex)
        {
            Tracks.Remove(optimisticRow);
            optimisticRow.Dispose();
            RebuildFilteredTracksView();
            Error = ex.Message;
        }
    }
    
    [RelayCommand]
    private async Task RemoveSelectedTrackAsync(TrackDto track, CancellationToken ct = default)
    {
        if (track is null) return;
        if (Playlist is null || Playlist.Id <= 0) return;
        if (!CanManage) return;

        Error = null;

        // Must exist in current playlist to remove
        var row = FindRow(track.Id);
        if (row is null)
        {
            // Not an error; UI may be slightly stale
            return;
        }

        // Optimistic UI remove
        var idx = Tracks.IndexOf(row);
        if (idx < 0) return;

        Tracks.RemoveAt(idx);
        RebuildFilteredTracksView();

        try
        {
            var resp = await _playlists.RemoveTrackAsync(Playlist.Id, (int)track.Id, ct);
            if (!resp.Success)
            {
                // rollback
                Tracks.Insert(idx, row);
                RebuildFilteredTracksView();
                Error = resp.Message;
                return;
            }

            // Now it’s really removed
            row.Dispose();
            
            OnPropertyChanged(nameof(PlaylistTracksVersion));

            await SaveOrderAsync(ct);
            await _refreshBus.RequestRefreshAsync();
            await _playlistTrackMembership.RefreshAsync(_myPlaylistsState.PlaylistIds, ct);

            // Optional: keep search open (usually better UX)
            // _search.CloseOverlay();
        }
        catch (Exception ex)
        {
            // rollback
            Tracks.Insert(idx, row);
            RebuildFilteredTracksView();
            Error = ex.Message;
        }
    }
    
    public bool ContainsTrackInCurrentPlaylist(long trackId)
        => Tracks.Any(t => t.Track.Id == trackId);
    
    [RelayCommand]
    private async Task ToggleTrackInPlaylistAsync(TrackDto track, CancellationToken ct = default)
    {
        if (track is null) return;

        if (ContainsTrackInCurrentPlaylist(track.Id))
        {
            // REMOVE
            await RemoveSelectedTrackAsync(track, ct); // call your existing remove logic/API
        }
        else
        {
            // ADD
            await AddSelectedTrackAsync(track, ct);    // call your existing add logic/API
        }

        RebuildFilteredTracksView(); 
    }
    
    private TrackRowViewModel? FindRow(long trackId) => Tracks.FirstOrDefault(x => x.Track.Id == trackId);

    [RelayCommand]
    private async Task OpenMembersAsync(CancellationToken ct = default)
    {
        if (Playlist is null) return;
        await _members.OpenAsync(Playlist.Id, ct);
    }
    
    partial void OnCanManageChanged(bool value)
    {
        OnPropertyChanged(nameof(CanEdit));
        // OnPropertyChanged(nameof(PermissionBadge));
        // OnPropertyChanged(nameof(PermissionBadgeOpacity));
    }
    
    [RelayCommand]
    private async Task SharePlaylistAsync(CancellationToken ct = default)
    {
        if (Playlist is null) return;

        Error = null;

        if (Playlist.IsPublic)
        {
            var link = ShareLinkBuilder.PlaylistMessage(Playlist.Id, null, $"🎧 Join Playlist on Stupify: {Playlist.Name}");
            await _share.ShareTextAsync(link, title: $"Share {Playlist.Name}", ct);
            return;
        }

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
    
    partial void OnSearchQueryChanged(string? value)
    {
        RebuildFilteredTracksView();
    }
    
    private void OnFavoriteChanged(long trackId, bool isFavorite)
    {
        // Update UI safely + update ALL duplicates in queue
        _ = Dispatcher.UIThread.InvokeAsync(() =>
        {
            foreach (var x in Tracks)
            {
                if (x.Track.Id == trackId)
                    x.IsFavorite = isFavorite;
            }
        });
    }
    
    partial void OnIsPublicChanged(bool value)
    {
        OnPropertyChanged(nameof(PublicToggleMenuText));
    }
    
    private void RebuildFilteredTracksView()
    {
        FilteredTracksView.Clear();

        var s = SearchQuery?.Trim();

        IEnumerable<TrackRowViewModel> q = Tracks;

        if (!string.IsNullOrWhiteSpace(s))
        {
            q = q.Where(r =>
                (!string.IsNullOrWhiteSpace(r.Track.Title) &&
                 r.Track.Title.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(r.Track.Artist) &&
                 r.Track.Artist.Contains(s, StringComparison.OrdinalIgnoreCase)));
        }

        foreach (var row in q)
            FilteredTracksView.Add(row);
    }
    
    public override void Dispose()
    {
        _tracksLoadCts?.Cancel();
        _tracksLoadCts?.Dispose();
        _tracksLoadCts = null;
        
        _favoritesBus.FavoriteChanged -= OnFavoriteChanged;

        foreach (var r in Tracks)
            r.Dispose();

        base.Dispose();
    }
}