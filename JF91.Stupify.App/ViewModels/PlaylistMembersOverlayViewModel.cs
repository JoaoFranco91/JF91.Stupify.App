using System;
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
    [ObservableProperty] private string? _error;

    [ObservableProperty] private int _playlistId;

    // Add form
    [ObservableProperty] private string _emailText = "";
    [ObservableProperty] private bool _newMemberCanManage;
    
    [ObservableProperty] private bool _canManage;

    public ObservableCollection<PlaylistMemberDto> Items { get; } = new();
    
    public bool CanEdit => CanManage;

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
        IsOpen = false;
        Error = null;
        EmailText = "";
        NewMemberCanManage = false;
        Items.Clear();
        PlaylistId = 0;
    }

    [RelayCommand]
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        if (IsBusy || PlaylistId <= 0) return;

        Error = null;
        IsBusy = true;

        try
        {
            var resp = await _playlists.MembersAsync(PlaylistId, ct);
            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message;
                Items.Clear();
                return;
            }
            
            var myEmail = _session.CurrentUser?.Email;
            var thisMember = resp.Data.FirstOrDefault(
                x => x.Email == myEmail
            );
            
            var canEdit = thisMember?.CanManage ?? false;
            CanManage = canEdit;

            Items.Clear();
            foreach (var m in resp.Data)
            {
                m.IsMe = (myEmail != null && string.Equals(m.Email, myEmail, StringComparison.OrdinalIgnoreCase));
                m.CanBeRemoved = canEdit && !m.IsOwner && !m.IsMe;
                m.CanBePermissionEdited = canEdit && !m.IsOwner && !m.IsMe;
                Items.Add(m);
            }
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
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

            // Optionally refresh members list (depends on backend behavior)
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
    {
        OnPropertyChanged(nameof(CanEdit));
    }
}