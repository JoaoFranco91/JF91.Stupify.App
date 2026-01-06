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
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class PlaylistMembersOverlayViewModel : ViewModelBase
{
    private readonly AuthSession _session;
    private readonly IPlaylistsApi _playlists;

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isLoadingMore;
    [ObservableProperty] private string? _error;

    [ObservableProperty] private int _playlistId;

    // Add form
    [ObservableProperty] private string _emailText = "";
    [ObservableProperty] private bool _newMemberCanManage;
    
    [ObservableProperty] private bool _canManage;

    public ObservableCollection<PlaylistMemberDto> Items { get; } = new();
    
    public bool CanEdit => CanManage;
    
    // paging state
    private int _page = 1;
    private const int _pageSize = 50;
    private bool _hasMore = true;
    
    // optional: prevent stale parallel loads
    private CancellationTokenSource? _loadCts;

    public PlaylistMembersOverlayViewModel(AuthSession session, IPlaylistsApi playlists)
    {
        _session = session;
        _playlists = playlists;
    }

    public async Task OpenAsync(int playlistId, CancellationToken ct = default)
    {
        PlaylistId = playlistId;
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
        EmailText = "";
        NewMemberCanManage = false;

        Items.Clear();
        PlaylistId = 0;

        ResetPaging();
        IsBusy = false;
        IsLoadingMore = false;
    }

    [RelayCommand]
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        if (IsBusy || PlaylistId <= 0) return;

        Error = null;
        IsBusy = true;
        IsLoadingMore = false;

        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);

        try
        {
            Items.Clear();
            ResetPaging();

            var resp = await _playlists.MembersAsync(BuildRequest(page: 1), linked.Token);
            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                Items.Clear();
                _hasMore = false;
                return;
            }

            ApplyComputedFlagsAndAppend(resp.Data, replace: true);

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
        if (!IsOpen) return;
        if (PlaylistId <= 0) return;

        if (IsBusy || IsLoadingMore) return;
        if (!_hasMore) return;

        Error = null;
        IsLoadingMore = true;

        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _loadCts.Token);

        try
        {
            var nextPage = _page + 1;

            var resp = await _playlists.MembersAsync(BuildRequest(page: nextPage), linked.Token);
            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                return; // keep _hasMore as-is
            }

            if (resp.Data.Count == 0)
            {
                _hasMore = false;
                return;
            }

            ApplyComputedFlagsAndAppend(resp.Data, replace: false);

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

    private void ResetPaging()
    {
        _page = 1;
        _hasMore = true;
    }

    private PlaylistMembersRequestDto BuildRequest(int page) => new()
    {
        PlaylistId = PlaylistId,
        Page = page,
        PageSize = _pageSize
    };
    
    private void ApplyComputedFlagsAndAppend(IReadOnlyList<PlaylistMemberDto> rows, bool replace)
    {
        var myEmail = _session.CurrentUser?.Email;

        // determine if I can manage from the returned page (page 1 will contain me, typically)
        var thisMember = rows.FirstOrDefault(x => x.Email == myEmail);
        var canEdit = thisMember?.CanManage ?? CanManage; // keep previous if not found on this page
        CanManage = canEdit;

        if (replace)
            Items.Clear();

        foreach (var m in rows)
        {
            // avoid duplicates across pages (defensive)
            if (!replace && Items.Any(x => x.UserId == m.UserId))
                continue;

            m.IsMe = (myEmail != null && string.Equals(m.Email, myEmail, StringComparison.OrdinalIgnoreCase));
            m.CanBeRemoved = canEdit && !m.IsOwner && !m.IsMe;
            m.CanBePermissionEdited = canEdit && !m.IsOwner && !m.IsMe;

            Items.Add(m);
        }
    }
    
    [RelayCommand]
    public async Task InviteAsync(CancellationToken ct = default)
    {
        if (PlaylistId <= 0) return;
        if (IsBusy) return;

        Error = null;

        var email = EmailText?.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            Error = "Enter a valid email.";
            return;
        }

        IsBusy = true;
        try
        {
            var resp = await _playlists.InviteByEmailAsync(new AddPlaylistMemberRequestDto
            {
                PlaylistId = PlaylistId,
                Email = email,
                CanManage = NewMemberCanManage
            }, ct);

            if (!resp.Success)
            {
                Error = resp.Message;
                return;
            }

            EmailText = "";
            NewMemberCanManage = false;

            // safest: refresh resets paging (and includes new member if backend returns it)
            await RefreshAsync(ct);
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    public async Task ToggleCanManageAsync(PlaylistMemberDto member, CancellationToken ct = default)
    {
        if (PlaylistId <= 0) return;
        if (IsBusy) return;

        Error = null;
        IsBusy = true;

        try
        {
            var newValue = !member.CanManage;

            var resp = await _playlists.UpdateMemberAsync(new UpdatePlaylistMemberRequestDto
            {
                PlaylistId = PlaylistId,
                UserId = member.UserId,
                CanManage = newValue
            }, ct);

            if (!resp.Success)
            {
                Error = resp.Message;
                return;
            }

            member.CanManage = newValue;

            // refresh computed flags for this row (in case rules change)
            var myEmail = _session.CurrentUser?.Email;
            member.IsMe = (myEmail != null && string.Equals(member.Email, myEmail, StringComparison.OrdinalIgnoreCase));
            member.CanBeRemoved = CanManage && !member.IsOwner && !member.IsMe;
            member.CanBePermissionEdited = CanManage && !member.IsOwner && !member.IsMe;

            // force UI refresh for this row
            var idx = Items.IndexOf(member);
            if (idx >= 0)
            {
                Items.RemoveAt(idx);
                Items.Insert(idx, member);
            }
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    public async Task RemoveAsync(PlaylistMemberDto member, CancellationToken ct = default)
    {
        if (PlaylistId <= 0) return;
        if (IsBusy) return;

        Error = null;
        IsBusy = true;

        try
        {
            var resp = await _playlists.RemoveMemberAsync(new DeletePlaylistMemberRequestDto
            {
                PlaylistId = PlaylistId,
                UserId = member.UserId
            }, ct);

            if (!resp.Success)
            {
                Error = resp.Message;
                return;
            }

            Items.Remove(member);
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }
    
    partial void OnCanManageChanged(bool value)
        => OnPropertyChanged(nameof(CanEdit));

    public override void Dispose()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        base.Dispose();
    }
}