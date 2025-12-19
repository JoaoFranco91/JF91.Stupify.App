using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Favorite;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Track;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class LibraryViewModel : ViewModelBase
{
    private readonly ITracksApi _tracks;
    private readonly IFavoritesApi _fav;
    private readonly IPlaybackEngine _player;
    private readonly INavigationService _nav;
    private readonly IPlayerViewModelFactory _playerFactory;
    private readonly IPlaybackQueue _queue;
    
    private readonly AddToPlaylistOverlayViewModel _addToPlaylist;

    [ObservableProperty] private string _query = "";
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string? _error;

    public ObservableCollection<TrackRowViewModel> Items { get; } = new();
    
    private bool _loadedOnce;

    public LibraryViewModel(ITracksApi tracks, IFavoritesApi fav, IPlaybackEngine player, INavigationService nav,
        IPlayerViewModelFactory playerFactory, IPlaybackQueue queue, AddToPlaylistOverlayViewModel addToPlaylist)
    {
        _tracks = tracks;
        _fav = fav;
        _player = player;
        _nav = nav;
        _playerFactory = playerFactory;
        _queue = queue;
        _addToPlaylist = addToPlaylist;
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
            Items.Clear();

            var resp = await _tracks.ListAsync(new TrackListRequestDto
            {
                Query = string.IsNullOrWhiteSpace(Query) ? null : Query,
                Page = 1,
                PageSize = 50,
                SortBy = "title",
                SortDir = "asc"
            }, ct);

            if (!resp.Success || resp.Data == null)
            {
                Error = resp.Message;
                return;
            }

            foreach (var t in resp.Data)
            {
                var row = new TrackRowViewModel(t, _fav);
                Items.Add(row);
                _ = row.LoadFavoriteAsync(ct); // fire and forget
            }
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsLoading = false; }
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
}
