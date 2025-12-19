using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls.Primitives;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.DTOs.Playlist;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class AddToPlaylistOverlayViewModel : ViewModelBase
{
    private readonly IPlaylistsApi _playlists;

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private string? _error;
    [ObservableProperty] private TrackDto? _track;

    public ObservableCollection<PlaylistDto> Playlists { get; } = new();

    public AddToPlaylistOverlayViewModel(IPlaylistsApi playlists)
        => _playlists = playlists;

    public async Task OpenAsync(TrackDto track, CancellationToken ct = default)
    {
        Track = track;
        Error = null;
        IsOpen = true;

        var resp = await _playlists.MyAsync(ct);
        Playlists.Clear();
        if (resp.Success && resp.Data != null)
            foreach (var p in resp.Data) Playlists.Add(p);
        else
            Error = resp.Message;
    }

    [RelayCommand]
    private void Close()
    {
        IsOpen = false;
        Track = null;
        Error = null;
    }

    [RelayCommand]
    private async Task AddToAsync(PlaylistDto playlist, CancellationToken ct = default)
    {
        if (Track is null) return;

        Error = null;
        try
        {
            // You already have add-track endpoint in details flow. Reuse it.
            var resp = await _playlists.AddTrackAsync(playlist.Id, Track.Id,ct);

            if (!resp.Success) { Error = resp.Message; return; }

            Close();
        }
        catch (Exception ex) { Error = ex.Message; }
    }
}
