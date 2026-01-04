using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Favorite;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class TrackRowViewModel : ViewModelBase
{
    private readonly IFavoritesApi _fav;
    private readonly IPlaybackEngine _player;
    private readonly IPlaybackQueue _queue;
    private readonly IPlaylistTrackMembership _playlistMembership;
    private readonly IFavoritesRefreshBus _favoritesBus;

    public TrackDto Track { get; }

    [ObservableProperty] private bool _isFavorite;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isPlaying;
    [ObservableProperty] private bool _isInQueue;
    [ObservableProperty] private bool _isInAnyPlaylist;
    
    public string FavoriteMenuText => IsFavorite 
        ? "Remove from favorites" 
        : "Add to favorites";
    
    public FontFamily FavoriteIconFont => GetFont(IsFavorite ? "FaSolid" : "FaLight");
    
    public string QueueMenuText => IsInQueue ? "Remove from queue" : "Add to queue";
    public FontFamily QueueIconFont => GetFont(IsInQueue ? "FaSolid" : "FaLight");

    public TrackRowViewModel(
        TrackDto track, 
        IFavoritesApi fav, 
        IPlaybackEngine player, 
        IPlaybackQueue queue,
        IPlaylistTrackMembership playlistMembership,
        IFavoritesRefreshBus favoritesBus)
    {
        Track = track;
        _fav = fav;
        _player = player;
        _queue = queue;
        _playlistMembership = playlistMembership;
        _favoritesBus = favoritesBus;

        // initial value
        UpdateIsPlaying();
        UpdateIsInQueue();
        UpdateIsInAnyPlaylist();

        // keep in sync globally
        _player.TrackChanged += OnTrackChanged;
        _queue.QueueChanged += OnQueueChanged;
        
        // keep playlist badge updated if playlists change
        _playlistMembership.Changed += OnPlaylistMembershipChanged;
    }

    public async Task LoadFavoriteAsync(CancellationToken ct = default)
    {
        try
        {
            var r = await _fav.IsFavoriteAsync(Track.Id, ct);
            if (r.Success && r.Data != null)
                IsFavorite = r.Data.IsFavorite;
        }
        catch
        {
            // swallow: row should never crash UI
        }
    }
    
    [RelayCommand]
    private async Task ToggleFavoriteAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;

        IsBusy = true;
        try
        {
            var r = await _fav.ToggleAsync(Track.Id, ct);

            if (!r.Success && r.Data == null)
                return;
            
            IsFavorite = r.Data.IsFavorite;
            _favoritesBus.PublishFavoriteChanged(Track.Id, IsFavorite);
        }
        finally
        {
            IsBusy = false;
        }
    }
    
    [RelayCommand]
    private void ToggleQueue()
    {
        if (IsInQueue)
        {
            _queue.RemoveTrack(Track.Id);
            return;
        }

        _queue.EnqueueLast(Track);
    }
    
    private void OnTrackChanged(object? sender, EventArgs e) => UpdateIsPlaying();
    private void OnQueueChanged(object? sender, EventArgs e) => UpdateIsInQueue();
    
    partial void OnIsFavoriteChanged(bool value)
    {
        OnPropertyChanged(nameof(FavoriteMenuText));
        OnPropertyChanged(nameof(FavoriteIconFont));
    }
    
    partial void OnIsInQueueChanged(bool value)
    {
        OnPropertyChanged(nameof(QueueMenuText));
        OnPropertyChanged(nameof(QueueIconFont));
    }
    
    private void UpdateIsPlaying() => IsPlaying = _player.Current?.Id == Track.Id;
    
    private void UpdateIsInQueue() => IsInQueue = _queue.ContainsTrack(Track.Id);
    
    private void OnPlaylistMembershipChanged(object? s, EventArgs e) => UpdateIsInAnyPlaylist();

    private void UpdateIsInAnyPlaylist() => IsInAnyPlaylist = _playlistMembership.ContainsTrack(Track.Id);

    public void Dispose()
    {
        _player.TrackChanged -= OnTrackChanged;
        _queue.QueueChanged -= OnQueueChanged;
        _playlistMembership.Changed -= OnPlaylistMembershipChanged;
    }
    
    private static FontFamily GetFont(string key)
    {
        var app = Application.Current;
        if (app is null)
            return FontFamily.Default;

        // Use current theme variant (important for theme-aware resources)
        var theme = app.ActualThemeVariant;

        if (app.TryFindResource(key, theme, out var value) && value is FontFamily ff)
            return ff;

        // fallback if not found
        return FontFamily.Default;
    }
}
