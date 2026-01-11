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
using JF91.Stupify.App.Core.DTOs.Favorite;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class FavoritesViewModel : ViewModelBase
{
    private readonly IFavoritesApi _favorites;
    private readonly ITracksApi _tracks;
    private readonly INavigationService _nav;
    private readonly IPlayerViewModelFactory _playerFactory;
    private readonly IPlaybackEngine _player;
    private readonly IPlaybackQueue _queue;
    private readonly IPlaylistTrackMembership _playlistTrackMembership;
    private readonly IFavoritesRefreshBus _favoritesBus;

    private readonly AddToPlaylistOverlayViewModel _addToPlaylist;

    public IPlaybackEngine Player => _player;
    public ObservableCollection<TrackRowViewModel> Items { get; } = new();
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

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _isLoadingMore;
    [ObservableProperty] private string? _error;
    [ObservableProperty] private string? _searchQuery;
    [ObservableProperty] private TrackRowViewModel? _selectedItem;
    
    private bool _loadedOnce;
    
    // paging state
    private int _page = 1;
    private const int _pageSize = 50;
    private bool _hasMore = true;
    
    // optional: prevent stale parallel loads
    private CancellationTokenSource? _loadCts;

    public FavoritesViewModel(
        IFavoritesApi favorites,
        ITracksApi tracks,
        INavigationService nav,
        IPlayerViewModelFactory playerFactory,
        IPlaybackEngine player,
        IPlaybackQueue queue,
        IPlaylistTrackMembership playlistTrackMembership,
        IFavoritesRefreshBus favoritesBus,
        AddToPlaylistOverlayViewModel addToPlaylist)
    {
        _favorites = favorites;
        _tracks = tracks;
        _nav = nav;
        _playerFactory = playerFactory;
        _player = player;
        _queue = queue;
        _playlistTrackMembership = playlistTrackMembership;
        _favoritesBus = favoritesBus;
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
        
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);
        
        Error = null;
        IsLoading = true;
        IsLoadingMore = false;

        try
        {
            // full reload
            foreach (var old in Items) old.Dispose();
            
            Items.Clear();
            
            ResetPaging();

            var resp = await _favorites.ListAsync(BuildRequest(page: 1), linked.Token);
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

            var resp = await _favorites.ListAsync(BuildRequest(nextPage), linked.Token);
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
    
    private void ResetPaging()
    {
        _page = 1;
        _hasMore = true;
    }
    
    private FavoriteListRequestDto BuildRequest(int page) => new()
    {
        Page = page,
        PageSize = _pageSize,
        SortBy = "createdAt",
        SortDir = "desc"
    };
    
    private void AppendRows(IReadOnlyList<FavoriteTrackDto> favs, CancellationToken ct)
    {
        foreach (var f in favs)
        {
            // avoid duplicates if backend ever repeats pages
            if (Items.Any(x => x.Track.Id == f.TrackId))
                continue;

            var t = new TrackDto
            {
                Id = f.TrackId,
                Title = f.Title,
                Artist = f.Artist,
                Album = f.Album,
                Genre = f.Genre,
                Year = f.Year,
                DurationSeconds = f.DurationSeconds,
            };

            var row = new TrackRowViewModel(
                t,
                _favorites,
                _player,
                _queue,
                _playlistTrackMembership,
                _favoritesBus)
            {
                IsFavorite = true
            };

            Items.Add(row);
        }
    }

    [RelayCommand]
    public async Task PlayAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        Error = null;

        try
        {
            // IMPORTANT: build queue from what's currently visible (FilteredItems)
            var tracks = FilteredItems.Select(x => x.Track).ToList();
            var idx = tracks.FindIndex(t => t.Id == row.Track.Id);
            if (idx < 0) idx = 0;

            await _queue.PlayQueueAsync(tracks, idx, ct);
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
        await PlayAsync(row, ct);

        // keep selection visuals off
        SelectedItem = null;
    }
    
    [RelayCommand]
    private async Task RemoveFromFavoritesAsync(TrackRowViewModel row, CancellationToken ct = default)
    {
        if (row is null) return;

        Error = null;

        try
        {
            // This will toggle favorite AND publish via TrackRowViewModel
            if (row.ToggleFavoriteCommand is IAsyncRelayCommand asyncCmd)
                await asyncCmd.ExecuteAsync(null);
            else
                row.ToggleFavoriteCommand.Execute(null);

            // No PublishFavoriteChanged here
            // No LoadAsync here (bus handler will refresh)
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }
    
    partial void OnSearchQueryChanged(string? value) => OnPropertyChanged(nameof(FilteredItems));
    
    private void OnFavoriteChanged(long trackId, bool isFavorite)
    {
        // bus uses long, your domain uses int
        if (trackId <= 0 || trackId > int.MaxValue)
            return;

        var id = (int)trackId;

        _ = Dispatcher.UIThread.InvokeAsync(() =>
        {
            // If removed -> remove from list immediately
            if (!isFavorite)
            {
                var toRemove = Items.Where(x => x.Track.Id == id).ToList();
                foreach (var r in toRemove)
                {
                    Items.Remove(r);
                    r.Dispose();
                }

                OnPropertyChanged(nameof(FilteredItems));
                return;
            }

            // If added -> already present? just mark it and exit
            var existing = Items.FirstOrDefault(x => x.Track.Id == id);
            if (existing != null)
            {
                existing.IsFavorite = true;
                OnPropertyChanged(nameof(FilteredItems));
                return;
            }

            // Add placeholder row at top (nice UX)
            var placeholderTrack = new TrackDto
            {
                Id = id,
                Title = "Loading…",
                Artist = "",
                Album = ""
            };

            var placeholderRow = new TrackRowViewModel(
                placeholderTrack,
                _favorites,
                _player,
                _queue,
                _playlistTrackMembership,
                _favoritesBus)
            {
                IsFavorite = true
            };

            Items.Insert(0, placeholderRow);
            OnPropertyChanged(nameof(FilteredItems));

            // Fetch full data and swap row (so UI updates even if TrackDto is not observable)
            _ = Task.Run(async () =>
            {
                try
                {
                    var tr = await _tracks.GetByIdAsync(id, CancellationToken.None);
                    if (!tr.Success || tr.Data == null) return;

                    await Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        var idx = Items.IndexOf(placeholderRow);
                        if (idx < 0) return; // row was removed meanwhile

                        // remove old row
                        Items.RemoveAt(idx);
                        placeholderRow.Dispose();

                        // insert the real row
                        var realRow = new TrackRowViewModel(
                            tr.Data,
                            _favorites,
                            _player,
                            _queue,
                            _playlistTrackMembership,
                            _favoritesBus)
                        {
                            IsFavorite = true
                        };

                        Items.Insert(idx, realRow);

                        OnPropertyChanged(nameof(FilteredItems));
                    });
                }
                catch
                {
                    // swallow
                }
            });
        });
    }

    
    public override void Dispose()
    {
        _favoritesBus.FavoriteChanged -= OnFavoriteChanged;

        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;

        foreach (var r in Items) r.Dispose();

        base.Dispose();
    }
}