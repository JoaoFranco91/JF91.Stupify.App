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
using JF91.Stupify.App.Core.Abstractions.Shell;
using JF91.Stupify.App.Core.Abstractions.Track;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class LibraryViewModel : ViewModelBase
{
    private CancellationTokenSource? _searchDebounceCts;
    
    // optional: prevent stale parallel loads
    private CancellationTokenSource? _loadCts;
    
    private readonly ITracksApi _tracks;
    private readonly IFavoritesApi _fav;
    private readonly IPlaybackEngine _player;
    private readonly INavigationService _nav;
    private readonly IPlayerViewModelFactory _playerFactory;
    private readonly IPlaybackQueue _queue;
    private readonly IPlaylistTrackMembership _playlistTrackMembership;
    private readonly IFavoritesRefreshBus _favoritesBus;
    private readonly IShellNavigator _shell;
    private readonly AddToPlaylistOverlayViewModel _addToPlaylist;

    [ObservableProperty] private string _query = "";
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _isLoadingMore;
    [ObservableProperty] private string? _error;
    [ObservableProperty] private TrackRowViewModel? _selectedItem;

    public IPlaybackEngine Player => _player;
    public ObservableCollection<TrackRowViewModel> Items { get; } = new();
    
    private bool _loadedOnce;
    
    // paging state
    private int _page = 1;
    private const int _pageSize = 50;
    private bool _hasMore = true;

    public LibraryViewModel(
        ITracksApi tracks, 
        IFavoritesApi fav, 
        IPlaybackEngine player, 
        INavigationService nav,
        IPlayerViewModelFactory playerFactory, 
        IPlaybackQueue queue, 
        IPlaylistTrackMembership playlistTrackMembership, 
        IFavoritesRefreshBus favoritesBus,
        IShellNavigator shell,
        AddToPlaylistOverlayViewModel addToPlaylist)
    {
        _tracks = tracks;
        _fav = fav;
        _player = player;
        _nav = nav;
        _playerFactory = playerFactory;
        _queue = queue;
        _playlistTrackMembership = playlistTrackMembership;
        _favoritesBus = favoritesBus;
        _shell = shell;
        _addToPlaylist = addToPlaylist;
        
        _favoritesBus.FavoriteChanged += OnFavoriteChanged;
    }
    
    public async Task EnsureLoadedAsync(CancellationToken ct = default)
    {
        // ✅ If we already loaded before AND we still have data, do nothing.
        // ✅ If we have no items (or we previously failed), load again.
        if (_loadedOnce && Items.Count > 0 && string.IsNullOrWhiteSpace(Error))
            return;
        
        _loadedOnce = true;
        await LoadAsync(ct);
    }

    [RelayCommand]
    public async Task LoadAsync(CancellationToken ct = default)
    {
        if (IsLoading) return;
        
        // cancel any in-flight paging call
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);

        Error = null;
        IsLoading = true;
        IsLoadingMore = false;
        
        try
        {
            // Full reload => dispose old rows
            foreach (var old in Items)
                old.Dispose();
            
            Items.Clear();
            
            ResetPaging();

            var resp = await _tracks.ListAsync(BuildRequest(page: 1), linked.Token);

            if (!resp.Success || resp.Data == null)
            {
                Error = resp.Message;
                _hasMore = false;
                return;
            }

            AppendRows(resp.Data, linked.Token);

            // if backend returned less than pageSize => no more pages
            _hasMore = resp.Data.Count >= _pageSize;
            _page = 1;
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
            IsLoading = false;
        }
    }
    
    [RelayCommand]
    public async Task LoadMoreAsync(CancellationToken ct = default)
    {
        if (IsLoading || IsLoadingMore) return;
        if (!_hasMore) return;
        
        IsLoadingMore = true;

        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);

        Error = null;

        try
        {
            var nextPage = _page + 1;

            var resp = await _tracks.ListAsync(BuildRequest(nextPage), linked.Token);

            if (!resp.Success || resp.Data == null)
            {
                Error = resp.Message;
                // keep _hasMore as-is (don’t lock user out because of a transient failure)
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
    
    [RelayCommand]
    public async Task PlayAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        Error = null;

        try
        {
            // Build queue from what’s currently visible in this list
            var tracks = Items.Select(x => x.Track).ToList();
            var idx = tracks.FindIndex(t => t.Id == row.Track.Id);
            if (idx < 0) idx = 0;

            await _queue.PlayQueueAsync(tracks, idx, ct);

            // Navigate to Player
            _nav.NavigateTo(_playerFactory.Create(tracks[idx]));
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }
    
    [RelayCommand]
    private async Task AddToPlaylistAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        await _addToPlaylist.OpenAsync(row.Track, ct);
    }
    
    [RelayCommand]
    private async Task RowTappedAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        if (row is null) return;
        await PlayFromVisibleListAsync(row, ct);

        // Optional: keep selection visuals off completely
        SelectedItem = null;
    }
    
    [RelayCommand]
    private async Task OpenTrackInfoAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        if (row?.Track is null) return;
        await _shell.OpenTrackDetailsAsync(row.Track.Id, ct);
    }

    private async Task PlayFromVisibleListAsync(TrackRowViewModel value, CancellationToken ct = default)
    {
        var tracks = Items.Select(x => x.Track).ToList();
        var idx = tracks.FindIndex(t => t.Id == value.Track.Id);
        if (idx < 0) idx = 0;

        // If user tapped the currently playing track again -> restart from 0
        if (_player.Current?.Id == value.Track.Id)
        {
            await _player.SeekAsync(0, ct);

            // if paused, make sure it plays
            if (!_player.IsPlaying)
                await _player.TogglePauseAsync(ct);

            return;
        }

        // Normal case: rebuild queue and play from that index
        await _queue.PlayQueueAsync(tracks, idx, ct);
    }
    
    partial void OnQueryChanged(string value)
    {
        // cancel pending debounce
        _searchDebounceCts?.Cancel();
        _searchDebounceCts?.Dispose();

        // optional: don’t search for very short strings
        // if (value?.Length < 2) return;

        var cts = new CancellationTokenSource();
        _searchDebounceCts = cts;

        _ = DebouncedSearchAsync(value, cts.Token);
    }

    private async Task DebouncedSearchAsync(string value, CancellationToken debounceCt)
    {
        try
        {
            // debounce time (Spotify-ish)
            await Task.Delay(350, debounceCt);

            // ignore if canceled
            debounceCt.ThrowIfCancellationRequested();

            // IMPORTANT: do not pass debounceCt into the real load
            await LoadAsync(CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // expected
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }
    
    private void ResetPaging()
    {
        _page = 1;
        _hasMore = true;
    }

    private TrackListRequestDto BuildRequest(int page) => new()
    {
        Query = string.IsNullOrWhiteSpace(Query) ? null : Query.Trim(),
        Page = page,
        PageSize = _pageSize,
        SortBy = "title",
        SortDir = "asc"
    };
    
    private void AppendRows(IReadOnlyList<TrackDto> tracks, CancellationToken ct)
    {
        foreach (var t in tracks)
        {
            var row = new TrackRowViewModel(
                t, 
                _fav, 
                _player, 
                _queue, 
                _playlistTrackMembership,
                _favoritesBus);
            Items.Add(row);

            _ = row.LoadFavoriteAsync(ct); // ct here is linked.Token from LoadAsync/LoadMoreAsync
        }
    }
    
    private void OnFavoriteChanged(long trackId, bool isFavorite)
    {
        // Ensure we update UI safely
        _ = Dispatcher.UIThread.InvokeAsync(() =>
        {
            var row = Items.FirstOrDefault(x => x.Track.Id == trackId);
            if (row != null)
                row.IsFavorite = isFavorite;
        });
    }
    
    public override void Dispose()
    {
        _favoritesBus.FavoriteChanged -= OnFavoriteChanged;
        base.Dispose();
    }
}
