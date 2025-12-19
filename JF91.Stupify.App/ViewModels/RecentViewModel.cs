using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Favorite;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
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

    public ObservableCollection<PlaybackRecentItemDto> Items { get; } = new();

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string? _error;

    private bool _loadedOnce;

    public RecentViewModel(
        IPlaybackApi playback,
        ITracksApi tracks,
        IFavoritesApi fav,
        AddToPlaylistOverlayViewModel addToPlaylist,
        INavigationService nav,
        IPlayerViewModelFactory playerFactory,
        IPlaybackEngine player,
        IPlaybackQueue queue)
    {
        _playback = playback;
        _tracks = tracks;
        _fav = fav;
        _addToPlaylist = addToPlaylist;

        _nav = nav;
        _playerFactory = playerFactory;
        _player = player;
        _queue = queue;
    }

    public async Task EnsureLoadedAsync(CancellationToken ct = default)
    {
        if (_loadedOnce) return;
        _loadedOnce = true;

        await RefreshAsync(ct);
    }

    [RelayCommand]
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;

        Error = null;
        IsBusy = true;

        try
        {
            var resp = await _playback.RecentAsync(new PlaybackRecentRequestDto
            {
                Page = 1,
                PageSize = 50
            }, ct);

            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                Items.Clear();
                return;
            }

            Items.Clear();
            foreach (var x in resp.Data)
                Items.Add(x);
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
    public Task PlayAsync(PlaybackRecentItemDto item, CancellationToken ct = default)
        => PlayInternalAsync(item, startPositionSeconds: 0, ct);

    [RelayCommand]
    public Task ResumeAsync(PlaybackRecentItemDto item, CancellationToken ct = default)
        => PlayInternalAsync(item, startPositionSeconds: item.PositionSeconds, ct);

    private async Task PlayInternalAsync(PlaybackRecentItemDto item, int startPositionSeconds, CancellationToken ct)
    {
        Error = null;

        try
        {
            var trackResp = await _tracks.GetByIdAsync(item.TrackId, ct);
            if (!trackResp.Success || trackResp.Data is null)
            {
                Error = trackResp.Message;
                return;
            }

            var track = trackResp.Data;

            await _queue.PlayQueueAsync(new List<TrackDto> { track }, startIndex: 0, ct);
            if (startPositionSeconds > 0)
                await _player.SeekAsync(startPositionSeconds, ct);

            _nav.NavigateTo(_playerFactory.Create(track));
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }

    // ✅ NEW: toggle favorite from Recent row
    [RelayCommand]
    public async Task ToggleFavoriteAsync(PlaybackRecentItemDto item, CancellationToken ct = default)
    {
        Error = null;

        try
        {
            var trackResp = await _tracks.GetByIdAsync(item.TrackId, ct);
            if (!trackResp.Success || trackResp.Data is null)
            {
                Error = trackResp.Message;
                return;
            }

            var r = await _fav.ToggleAsync(trackResp.Data.Id, ct);
            if (!r.Success)
                Error = r.Message;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }

    // ✅ NEW: open “Add to playlist” overlay from Recent row
    [RelayCommand]
    public async Task AddToPlaylistAsync(PlaybackRecentItemDto item, CancellationToken ct = default)
    {
        Error = null;

        try
        {
            var trackResp = await _tracks.GetByIdAsync(item.TrackId, ct);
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
}
