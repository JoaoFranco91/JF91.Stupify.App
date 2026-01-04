using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Favorite;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class UpNextViewModel : ViewModelBase
{
    private readonly IPlaybackQueue _queue;
    private readonly IFavoritesApi _fav;
    private readonly IPlaybackEngine _player;
    private readonly IPlaylistTrackMembership _playlistMembership;
    private readonly IFavoritesRefreshBus _favoritesBus;
    private readonly AddToPlaylistOverlayViewModel _addToPlaylist;
    
    public IPlaybackEngine Player => _player;

    public ObservableCollection<UpNextRowViewModel> Items { get; } = new();
    public int CurrentIndex => _queue.CurrentIndex;
    
    [ObservableProperty] private string? _searchQuery;
    [ObservableProperty] private UpNextRowViewModel? _selectedItem;
    
    public IEnumerable<UpNextRowViewModel> FilteredItems
    {
        get
        {
            var q = Items.AsEnumerable();
            var s = SearchQuery?.Trim();

            if (!string.IsNullOrWhiteSpace(s))
            {
                q = q.Where(x =>
                    (!string.IsNullOrWhiteSpace(x.Row.Track.Title) && x.Row.Track.Title.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(x.Row.Track.Artist) && x.Row.Track.Artist.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(x.Row.Track.Album) && x.Row.Track.Album.Contains(s, StringComparison.OrdinalIgnoreCase)));
            }

            return q;
        }
    }

    public UpNextViewModel(
        IPlaybackQueue queue,
        IFavoritesApi fav,
        IPlaybackEngine player,
        IPlaylistTrackMembership playlistMembership,
        IFavoritesRefreshBus favoritesBus,
        AddToPlaylistOverlayViewModel addToPlaylist
    )
    {
        _queue = queue;
        _fav = fav;
        _player = player;
        _playlistMembership = playlistMembership;
        _favoritesBus = favoritesBus;
        _addToPlaylist = addToPlaylist;

        // initial build
        RebuildRows();

        // refresh rows whenever queue changes
        if (_queue is INotifyPropertyChanged npc)
        {
            npc.PropertyChanged += OnQueuePropertyChanged;
        }

        // some implementations only raise QueueChanged
        _queue.QueueChanged += OnQueueChanged;
        
        _favoritesBus.FavoriteChanged += OnFavoriteChanged;
    }
    
    [RelayCommand]
    private async Task RowTappedAsync(UpNextRowViewModel row, CancellationToken ct = default)
    {
        if (row is null) return;

        await PlayAtAsync(row, ct);
        SelectedItem = null;
    }

    [RelayCommand]
    private Task PlayAtAsync(UpNextRowViewModel row, CancellationToken ct = default)
    {
        var idx = IndexOf(row.Item);
        return idx < 0 ? Task.CompletedTask : _queue.JumpToAsync(idx, ct);
    }

    [RelayCommand]
    private void Remove(UpNextRowViewModel row)
    {
        var idx = IndexOf(row.Item);
        if (idx >= 0) _queue.RemoveAt(idx);
    }

    [RelayCommand]
    private void MoveUp(UpNextRowViewModel row)
    {
        var idx = IndexOf(row.Item);
        if (idx > 0) _queue.Move(idx, idx - 1);
    }

    [RelayCommand]
    private void MoveDown(UpNextRowViewModel row)
    {
        var idx = IndexOf(row.Item);
        if (idx >= 0 && idx < _queue.Items.Count - 1) _queue.Move(idx, idx + 1);
    }

    [RelayCommand]
    private void Clear() => _queue.Clear();
    
    [RelayCommand]
    private Task AddToPlaylistAsync(UpNextRowViewModel row, CancellationToken ct = default)
    {
        if (row?.Row?.Track is null) return Task.CompletedTask;
        return _addToPlaylist.OpenAsync(row.Row.Track, ct);
    }
    
    private int IndexOf(QueueItem item)
    {
        var items = _queue.Items;
        for (int i = 0; i < items.Count; i++)
            if (ReferenceEquals(items[i], item) || items[i].Track.Id == item.Track.Id)
                return i;

        return -1;
    }
    
    partial void OnSearchQueryChanged(string? value) => OnPropertyChanged(nameof(FilteredItems));
    
    private void OnQueuePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IPlaybackQueue.Items) or nameof(IPlaybackQueue.CurrentIndex))
        {
            RebuildRows();
        }
    }

    private void OnQueueChanged(object? sender, EventArgs e)
    {
        RebuildRows();
    }

    private void RebuildRows()
    {
        // dispose old rows
        foreach (var old in Items)
            old.Row.Dispose();

        Items.Clear();

        foreach (var qi in _queue.Items)
        {
            // assuming QueueItem.Track is TrackDto (as in your existing code)
            var row = new TrackRowViewModel(
                qi.Track,
                _fav,
                _player,
                _queue,
                _playlistMembership,
                _favoritesBus);

            // queue list should reflect current favorite state too
            _ = row.LoadFavoriteAsync();

            Items.Add(new UpNextRowViewModel(qi, row));
        }

        OnPropertyChanged(nameof(CurrentIndex));
        OnPropertyChanged(nameof(FilteredItems));
    }
    
    private void OnFavoriteChanged(long trackId, bool isFavorite)
    {
        // Update UI safely + update ALL duplicates in queue
        _ = Dispatcher.UIThread.InvokeAsync(() =>
        {
            foreach (var x in Items)
            {
                if (x.Row.Track.Id == trackId)
                    x.Row.IsFavorite = isFavorite;
            }
        });
    }
    
    public override void Dispose()
    {
        if (_queue is INotifyPropertyChanged npc)
            npc.PropertyChanged -= OnQueuePropertyChanged;

        _queue.QueueChanged -= OnQueueChanged;
        _favoritesBus.FavoriteChanged -= OnFavoriteChanged;

        foreach (var x in Items)
            x.Row.Dispose();

        Items.Clear();

        base.Dispose();
    }
}
