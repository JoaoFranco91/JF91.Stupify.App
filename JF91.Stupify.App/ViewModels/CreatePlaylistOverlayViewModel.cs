using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls.Primitives;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.DTOs.Playlist;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Enums;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class CreatePlaylistOverlayViewModel : ViewModelBase
{
    private readonly IPlaylistsApi _playlists;
    private readonly IPlaylistTrackMembership _playlistMembership;

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string? _error;
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private TrackDto? _track;
    
    [ObservableProperty] private OverlayPresentation _presentation = OverlayPresentation.Sheet;

    public string HeaderText
        => Track is null ? "Create playlist" : $"Add \"{Track.Title}\" to a new playlist";

    public CreatePlaylistOverlayViewModel(IPlaylistsApi playlists, IPlaylistTrackMembership playlistMembership)
    {
        _playlists = playlists;
        _playlistMembership = playlistMembership;
    }
    
    public Task OpenAsync(TrackDto track) => OpenAsync(track, OverlayPresentation.Sheet);
    public Task OpenAsModalAsync(TrackDto track) => OpenAsync(track, OverlayPresentation.Modal);

    public Task OpenAsync(TrackDto track, OverlayPresentation presentation)
    {
        Presentation = presentation;
        Track = track;
        Name = string.Empty;
        Error = null;
        IsBusy = false;
        IsOpen = true;

        OnPropertyChanged(nameof(HeaderText));
        return Task.CompletedTask;
    }

    [RelayCommand]
    private void Close()
    {
        IsOpen = false;
        IsBusy = false;
        Error = null;
        Name = string.Empty;
        Track = null;
        Presentation = OverlayPresentation.Sheet;
        OnPropertyChanged(nameof(HeaderText));
    }

    [RelayCommand]
    private async Task CreateAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;
        if (Track is null) { Error = "No track."; return; }

        var name = (Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name)) { Error = "Please enter a playlist name."; return; }

        Error = null;
        IsBusy = true;

        try
        {
            var created = await _playlists.CreateAsync(new PlaylistCreateRequestDto { Name = name }, ct);
            if (!created.Success || created.Data is null) { Error = created.Message; return; }

            var add = await _playlists.AddTrackAsync(created.Data.Id, Track.Id, ct);
            if (!add.Success) { Error = add.Message; return; }

            _playlistMembership.MarkTrackAdded(Track.Id);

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
}
