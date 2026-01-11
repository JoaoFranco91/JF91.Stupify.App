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
using JF91.Stupify.App.Core.Abstractions.Track;
using JF91.Stupify.App.Core.DTOs.Playback;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class RecentViewModel : ViewModelBase
{
    private readonly IPlaybackApi _playback;
    private readonly ITracksApi _tracks;
    private readonly IFavoritesApi _fav;
    private readonly AddToPlaylistOverlayViewModel _addToPlaylist;

    private readonly INavigationService _nav;
    private readonly IPlayerViewModelFactory _playerFactory;
    private readonly IPlaybackEngine _player;
    private readonly IPlaybackQueue _queue;
    private readonly IPlaylistTrackMembership _playlistMembership;
    private readonly IFavoritesRefreshBus _favoritesBus;
    
    public IPlaybackEngine Player => _player;

    public ObservableCollection<TrackRowViewModel> Items { get; } = new();

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isLoadingMore;
    [ObservableProperty] private string? _error;
    [ObservableProperty] private string? _searchQuery;
    [ObservableProperty] private TrackRowViewModel? _selectedItem;
    
    public IEnumerable<TrackRowViewModel> FilteredItems
    {
        get
        {
            var q = Items.AsEnumerable();
            var s = SearchQuery?.Trim();

            if (!string.IsNullOrWhiteSpace(s))
            {
                q = q.Where(r =>
                    (!string.IsNullOrWhiteSpace(r.Track.Title) && r.Track.Title.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(r.Track.Artist) && r.Track.Artist.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(r.Track.Album) && r.Track.Album.Contains(s, StringComparison.OrdinalIgnoreCase)));
            }

            return q;
        }
    }

    private bool _loadedOnce;
    
    // paging state
    private int _page = 1;
    private const int _pageSize = 50;
    private bool _hasMore = true;
    
    // optional: prevent stale parallel loads
    private CancellationTokenSource? _loadCts;

    public RecentViewModel(
        IPlaybackApi playback,
        ITracksApi tracks,
        IFavoritesApi fav,
        AddToPlaylistOverlayViewModel addToPlaylist,
        INavigationService nav,
        IPlayerViewModelFactory playerFactory,
        IPlaybackEngine player,
        IPlaybackQueue queue,
        IPlaylistTrackMembership playlistMembership,
        IFavoritesRefreshBus favoritesBus)
    {
        _playback = playback;
        _tracks = tracks;
        _fav = fav;
        _addToPlaylist = addToPlaylist;

        _nav = nav;
        _playerFactory = playerFactory;
        _player = player;
        _queue = queue;
        _playlistMembership = playlistMembership;
        _favoritesBus = favoritesBus;
        
        _favoritesBus.FavoriteChanged += OnFavoriteChanged;
    }

    public async Task EnsureLoadedAsync(CancellationToken ct = default)
    {
        // ✅ If we already loaded before AND we still have data, do nothing.
        // ✅ If we have no items (or we previously failed), load again.
        if (_loadedOnce && Items.Count > 0 && string.IsNullOrWhiteSpace(Error))
            return;
        
        _loadedOnce = true;
        await RefreshAsync(ct);
    }

    [RelayCommand]
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;
        
        // cancel any in-flight paging call
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);

        Error = null;
        IsBusy = true;
        IsLoadingMore = false;

        try
        {
            // full reload
            foreach (var old in Items) old.Dispose();
            Items.Clear();

            ResetPaging();
            
            var resp = await _playback.RecentAsync(BuildRequest(page: 1), linked.Token);

            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                _hasMore = false;
                OnPropertyChanged(nameof(FilteredItems));
                return;
            }
            
            AppendRows(resp.Data, linked.Token);

            _hasMore = resp.Data.Count >= _pageSize;
            _page = 1;

            OnPropertyChanged(nameof(FilteredItems));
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
            IsBusy = false;
        }
    }
    
    [RelayCommand]
    public async Task LoadMoreAsync(CancellationToken ct = default)
    {
        if (IsBusy || IsLoadingMore) return;
        if (!_hasMore) return;

        IsLoadingMore = true;

        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);

        Error = null;

        try
        {
            var nextPage = _page + 1;

            var resp = await _playback.RecentAsync(BuildRequest(nextPage), linked.Token);

            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                return;
            }

            if (resp.Data.Count == 0)
            {
                _hasMore = false;
                return;
            }

            AppendRows(resp.Data, linked.Token);

            _page = nextPage;
            _hasMore = resp.Data.Count >= _pageSize;

            OnPropertyChanged(nameof(FilteredItems));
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
            IsLoadingMore = false;
        }
    }
    
    private PlaybackRecentRequestDto BuildRequest(int page) => new()
    {
        Page = page,
        PageSize = _pageSize,
        SortBy = "title",
        SortDir = "asc"
    };
    
    private void ResetPaging()
    {
        _page = 1;
        _hasMore = true;
    }
    
    private void AppendRows(IReadOnlyList<PlaybackRecentItemDto> recents, CancellationToken ct)
    {
        foreach (var x in recents)
        {
            var t = new TrackDto
            {
                Id = x.TrackId,
                Title = x.Title,
                Artist = x.Artist,
                Album = x.Album
            };

            var row = new TrackRowViewModel(
                t,
                _fav,
                _player,
                _queue,
                _playlistMembership,
                _favoritesBus);

            Items.Add(row);

            _ = row.LoadFavoriteAsync(ct);
        }
    }
    
    [RelayCommand]
    private async Task RowTappedAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        if (row is null) return;
        await PlayAsync(row, ct);
        SelectedItem = null;
    }

    [RelayCommand]
    public async Task PlayAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        Error = null;

        try
        {
            // fetch full track for playback
            var trackResp = await _tracks.GetByIdAsync(row.Track.Id, ct);
            if (!trackResp.Success || trackResp.Data is null)
            {
                Error = trackResp.Message;
                return;
            }

            var track = trackResp.Data;

            await _queue.PlayQueueAsync(new List<TrackDto> { track }, 0, ct);
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }

    // ✅ NEW: open “Add to playlist” overlay from Recent row
    [RelayCommand]
    public async Task AddToPlaylistAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        Error = null;

        try
        {
            var trackResp = await _tracks.GetByIdAsync(row.Track.Id, ct);
            if (!trackResp.Success || trackResp.Data is null)
            {
                Error = trackResp.Message;
                return;
            }

            await _addToPlaylist.OpenAsync(trackResp.Data, ct);
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }
    
    partial void OnSearchQueryChanged(string? value) => OnPropertyChanged(nameof(FilteredItems));
    
    private void OnFavoriteChanged(long trackId, bool isFavorite)
    {
        _ = Dispatcher.UIThread.InvokeAsync(() =>
        {
            foreach (var row in Items.Where(x => x.Track.Id == trackId))
                row.IsFavorite = isFavorite;
        });
    }

    public override void Dispose()
    {
        _favoritesBus.FavoriteChanged -= OnFavoriteChanged;

        // also cancel pending load
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;

        // dispose rows
        foreach (var r in Items) r.Dispose();

        base.Dispose();
    }
}
