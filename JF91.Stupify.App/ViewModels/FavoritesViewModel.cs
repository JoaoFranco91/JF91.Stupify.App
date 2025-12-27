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

    private readonly AddToPlaylistOverlayViewModel _addToPlaylist;

    public ObservableCollection<TrackRowViewModel> Items { get; } = new();

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string? _error;
    
    private bool _loadedOnce;

    public FavoritesViewModel(
        IFavoritesApi favorites,
        ITracksApi tracks,
        INavigationService nav,
        IPlayerViewModelFactory playerFactory,
        IPlaybackEngine player,
        IPlaybackQueue queue,
        IPlaylistTrackMembership playlistTrackMembership,
        AddToPlaylistOverlayViewModel addToPlaylist)
    {
        _favorites = favorites;
        _tracks = tracks;
        _nav = nav;
        _playerFactory = playerFactory;
        _player = player;
        _queue = queue;
        _playlistTrackMembership = playlistTrackMembership;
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
        Error = null;
        IsLoading = true;

        try
        {
            foreach (var old in Items)
                old.Dispose();
            
            Items.Clear();

            var resp = await _favorites.ListAsync(new FavoriteListRequestDto
            {
                Page = 1,
                PageSize = 200,
                SortBy = "createdAt",
                SortDir = "desc"
            }, ct);

            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                return;
            }

            foreach (var f in resp.Data)
            {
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

                var row = new TrackRowViewModel(t, _favorites, _player, _queue, _playlistTrackMembership)
                {
                    IsFavorite = true
                };

                Items.Add(row);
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
            // Build queue from favorites list currently visible
            var tracks = Items.Select(x => x.Track).ToList();
            var idx = tracks.FindIndex(t => t.Id == row.Track.Id);
            if (idx < 0) idx = 0;

            await _queue.PlayQueueAsync(tracks, idx, ct);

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