using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.DTOs.Playlist;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Enums;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class AddToPlaylistOverlayViewModel : ViewModelBase
{
    private readonly IPlaylistsApi _playlists;
    private readonly IPlaylistTrackMembership _playlistTrackMembership;
    private readonly IMyPlaylistsState _myPlaylistsState;

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isLoadingMore;
    [ObservableProperty] private string? _error;
    [ObservableProperty] private TrackDto? _track;
    
    [ObservableProperty] private OverlayPresentation _presentation = OverlayPresentation.Sheet;

    public bool IsModalOpen => IsOpen && Presentation == OverlayPresentation.Modal;
    public bool IsSheetOpen => IsOpen && Presentation == OverlayPresentation.Sheet;
    
    public ObservableCollection<PlaylistPickRow> Items { get; } = new();
    
    // paging state
    private int _page = 1;
    private const int _pageSize = 10;
    private bool _hasMore = true;
    private CancellationTokenSource? _loadCts;

    public AddToPlaylistOverlayViewModel(
        IPlaylistsApi playlists, 
        IPlaylistTrackMembership playlistTrackMembership, 
        IMyPlaylistsState myPlaylistsState
    )
    {
        _playlists = playlists;
        _playlistTrackMembership = playlistTrackMembership;
        _myPlaylistsState = myPlaylistsState;
    }
    
    // Existing callers keep using this => Sheet by default
    public Task OpenAsync(TrackDto track, CancellationToken ct = default)
        => OpenAsync(track, OverlayPresentation.Sheet, ct);

    // Player calls this (or the overload below)
    public Task OpenAsModalAsync(TrackDto track, CancellationToken ct = default)
        => OpenAsync(track, OverlayPresentation.Modal, ct);

    public async Task OpenAsync(TrackDto track, OverlayPresentation presentation, CancellationToken ct = default)
    {
        if (IsBusy) return;
        
        Presentation = presentation;
        
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);
        
        Track = track;
        Error = null;
        IsOpen = true;
        IsBusy = true;
        IsLoadingMore = false;

        try
        {
            Items.Clear();
            _page = 1;
            _hasMore = true;
            
            var resp = await _playlists.MyAsync(BuildRequest(page: 1), linked.Token);
            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                _hasMore = false;
                return;
            }
            
            AppendRows(resp.Data);

            _page = 1;
            _hasMore = resp.Data.Count >= _pageSize;
            
            // Now resolve membership per playlist with limited concurrency
            await ResolveMembershipAsync(track.Id, ct);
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
    
    public async Task LoadMoreAsync(CancellationToken ct = default)
    {
        // must be open and have a track
        if (!IsOpen || Track is null) return;

        // don’t load more while busy (toggle/add/remove uses IsBusy)
        if (IsBusy || IsLoadingMore) return;

        if (!_hasMore) return;

        IsLoadingMore = true;
        Error = null;

        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);

        try
        {
            var nextPage = _page + 1;

            var resp = await _playlists.MyAsync(BuildRequest(nextPage), linked.Token);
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

            AppendRows(resp.Data);

            // update paging state
            _page = nextPage;
            _hasMore = resp.Data.Count >= _pageSize;

            // resolve membership ONLY for the newly appended rows
            // (safe + avoids re-checking the entire list every page)
            await ResolveMembershipForRowsAsync(Track.Id, resp.Data.Select(x => x.Id).ToHashSet(), ct);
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
    
    private void AppendRows(IReadOnlyList<PlaylistDto> playlists)
    {
        foreach (var p in playlists)
        {
            // prevent duplicates across pages
            if (Items.Any(x => x.Playlist.Id == p.Id))
                continue;

            // build the same row VM you already use today
            Items.Add(new PlaylistPickRow(p, this));
        }
    }
    
    private async Task ResolveMembershipForRowsAsync(int trackId, HashSet<int> playlistIds, CancellationToken ct)
    {
        using var gate = new SemaphoreSlim(4);

        var rows = Items.Where(r => playlistIds.Contains(r.Playlist.Id)).ToList();

        var tasks = rows.Select(async row =>
        {
            await gate.WaitAsync(ct);
            try
            {
                var details = await _playlists.GetByIdAsync(row.Playlist.Id, ct);
                if (!details.Success || details.Data is null) return;

                var isIn = ContainsTrack(details.Data, trackId);

                Dispatcher.UIThread.Post(() => row.IsInPlaylist = isIn);
            }
            catch
            {
                // swallow
            }
            finally
            {
                gate.Release();
            }
        });

        await Task.WhenAll(tasks);
    }
    
    private MyPlaylistsRequestDto BuildRequest(int page) => new()
    {
        Page = page,
        PageSize = _pageSize,
        SortBy = "updated_at",
        SortDir = "desc"
    };

    [RelayCommand]
    private void Close()
    {
        _loadCts?.Cancel();

        IsOpen = false;
        Track = null;
        Error = null;
        Items.Clear();
        IsBusy = false;
        IsLoadingMore = false;

        _page = 1;
        _hasMore = true;

        Presentation = OverlayPresentation.Sheet;
    }

    [RelayCommand]
    private async Task AddToAsync(PlaylistDto playlist, CancellationToken ct = default)
    {
        if (Track is null || IsBusy) return;

        Error = null;
        IsBusy = true;
        try
        {
            // You already have add-track endpoint in details flow. Reuse it.
            var resp = await _playlists.AddTrackAsync
            (
                playlist.Id,
                Track.Id,
                ct
            );

            if (!resp.Success)
            {
                Error = resp.Message;
                return;
            }

            _playlistTrackMembership.MarkTrackAdded(Track.Id);

            Close();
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
    
    partial void OnIsOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(IsModalOpen));
        OnPropertyChanged(nameof(IsSheetOpen));
    }
    partial void OnPresentationChanged(OverlayPresentation value)
    {
        OnPropertyChanged(nameof(IsModalOpen));
        OnPropertyChanged(nameof(IsSheetOpen));
    }
    
    private async Task ResolveMembershipAsync(int trackId, CancellationToken ct)
    {
        // throttle: avoid firing 100 requests at once
        using var gate = new SemaphoreSlim(4);

        var tasks = Items.Select(async row =>
        {
            await gate.WaitAsync(ct);
            try
            {
                var details = await _playlists.GetByIdAsync(row.Playlist.Id, ct);
                if (!details.Success || details.Data is null) return;

                var isIn = ContainsTrack(details.Data, trackId);

                // update row on UI thread
                Dispatcher.UIThread.Post(() => row.IsInPlaylist = isIn);
            }
            catch
            {
                // swallow: a single playlist failing should not break overlay
            }
            finally
            {
                gate.Release();
            }
        });

        await Task.WhenAll(tasks);
    }
    
    private static bool ContainsTrack(PlaylistDetailsDto details, int trackId)
    {
        // Common patterns:
        // 1) details.Tracks : List<TrackDto>
        // 2) details.TrackIds : List<int>
        // 3) details.Items : etc.
        //
        // Replace this with your actual DTO fields:

        if (details?.TrackIds != null)
            return details.TrackIds.Contains(trackId);

        return false;
    }
    
    internal async Task ToggleForAsync(PlaylistPickRow row, CancellationToken ct = default)
    {
        if (Track is null) return;
        if (IsBusy || row.IsBusy) return;

        row.IsBusy = true;
        Error = null;

        try
        {
            ServiceResponse<bool> resp;

            if (row.IsInPlaylist)
            {
                resp = await _playlists.RemoveTrackAsync(row.Playlist.Id, Track.Id, ct);
                if (!resp.Success) { Error = resp.Message; return; }

                row.IsInPlaylist = false;
            }
            else
            {
                resp = await _playlists.AddTrackAsync(row.Playlist.Id, Track.Id, ct);
                if (!resp.Success) { Error = resp.Message; return; }

                row.IsInPlaylist = true;
            }

            // Keep global "in any playlist" accurate everywhere (player icon, library badges, etc.)
            var ids = _myPlaylistsState.PlaylistIds;
            if (ids.Count > 0)
                await _playlistTrackMembership.RefreshAsync(ids, ct);
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
        finally
        {
            row.IsBusy = false;
        }
    }
    
    public override void Dispose()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        base.Dispose();
    }
    
    public sealed partial class PlaylistPickRow : ObservableObject
    {
        private readonly AddToPlaylistOverlayViewModel _owner;

        public PlaylistDto Playlist { get; }

        [ObservableProperty] private bool _isInPlaylist;
        [ObservableProperty] private bool _isBusy;

        public string ActionText => IsInPlaylist ? "Remove" : "Add";
        public string ActionIcon => IsInPlaylist ? "\uf068" : "\uf067";
        public FontFamily ActionIconFont => GetFont("FaSolid");

        public PlaylistPickRow(PlaylistDto playlist, AddToPlaylistOverlayViewModel owner)
        {
            Playlist = playlist;
            _owner = owner;
        }

        [RelayCommand]
        private async Task ToggleAsync(CancellationToken ct = default)
            => await _owner.ToggleForAsync(this, ct);

        partial void OnIsInPlaylistChanged(bool value)
            => OnPropertyChanged(nameof(ActionIcon));
        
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
}
