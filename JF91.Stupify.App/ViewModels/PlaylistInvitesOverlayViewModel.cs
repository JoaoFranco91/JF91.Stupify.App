using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.DTOs.Playlist;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class PlaylistInvitesOverlayViewModel : ViewModelBase
{
    private readonly IPlaylistsApi _playlists;
    private readonly IPlaylistsRefreshBus _bus;

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isLoadingMore;
    [ObservableProperty] private string? _error;

    public ObservableCollection<PlaylistInviteDto> Items { get; } = new();
    
    // paging state
    private int _page = 1;
    private const int _pageSize = 10;
    private bool _hasMore = true;
    
    private CancellationTokenSource? _loadCts;

    public PlaylistInvitesOverlayViewModel(IPlaylistsApi playlists, IPlaylistsRefreshBus bus)
    {
        _playlists = playlists;
        _bus = bus;
    }

    public async Task OpenAsync(CancellationToken ct = default)
    {
        Error = null;
        IsOpen = true;
        await RefreshAsync(ct);
    }

    [RelayCommand]
    public void Close()
    {
        _loadCts?.Cancel();

        IsOpen = false;
        Error = null;

        Items.Clear();
        IsBusy = false;
        IsLoadingMore = false;

        _page = 1;
        _hasMore = true;
    }

    [RelayCommand]
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;

        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);

        Error = null;
        IsBusy = true;
        IsLoadingMore = false;

        try
        {
            Items.Clear();
            _page = 1;
            _hasMore = true;

            var resp = await _playlists.GetMyInvitesAsync(BuildRequest(page: 1), linked.Token);
            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                _hasMore = false;
                return;
            }

            AppendRows(resp.Data);

            _page = 1;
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
            IsBusy = false;
        }
    }

    public async Task LoadMoreAsync(CancellationToken ct = default)
    {
        // Must be open
        if (!IsOpen) return;

        // Avoid loading more during busy operations (accept/decline uses IsBusy)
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

            var resp = await _playlists.GetMyInvitesAsync(BuildRequest(page: nextPage), linked.Token);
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

    private void AppendRows(IReadOnlyList<PlaylistInviteDto> invites)
    {
        foreach (var x in invites)
        {
            // avoid duplicates across pages
            if (Items.Any(i => i.InviteId == x.InviteId))
                continue;

            Items.Add(x);
        }
    }
    
    private MyInvitesRequestDto BuildRequest(int page) => new()
    {
        Page = page,
        PageSize = _pageSize,
        SortBy = "created_at",
        SortDir = "desc"
    };

    [RelayCommand]
    public async Task AcceptAsync(PlaylistInviteDto invite, CancellationToken ct = default)
        => await ReplyAsync(invite, accept: true, ct);

    [RelayCommand]
    public async Task DeclineAsync(PlaylistInviteDto invite, CancellationToken ct = default)
        => await ReplyAsync(invite, accept: false, ct);

    private async Task ReplyAsync(PlaylistInviteDto invite, bool accept, CancellationToken ct)
    {
        if (IsBusy) return;

        Error = null;
        IsBusy = true;

        try
        {
            var resp = await _playlists.ReplyInviteAsync(new RespondPlaylistInviteRequestDto
            {
                InviteId = invite.InviteId,
                Accept = accept
            }, ct);

            if (!resp.Success)
            {
                Error = resp.Message;
                return;
            }

            // Decline: remove from list
            // Accept: remove from list + request playlists refresh so joined playlist appears
            Items.Remove(invite);

            if (accept)
                await _bus.RequestRefreshAsync();
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }
    
    public override void Dispose()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        base.Dispose();
    }
}