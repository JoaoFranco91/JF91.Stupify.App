using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Track;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class TrackDetailsViewModel : ViewModelBase
{
    private readonly ITracksApi _tracks;
    private readonly IPlaybackQueue _queue;

    public TrackDetailsNav? Nav { get; private set; }

    // ✅ Same pattern as PlaylistDetails
    public Action? RequestClose { get; set; }

    [ObservableProperty] private TrackDto? _track;
    [ObservableProperty] private string? _error;
    [ObservableProperty] private bool _isBusy;

    public TrackDetailsViewModel(ITracksApi tracks, IPlaybackQueue queue)
    {
        _tracks = tracks;
        _queue = queue;
    }

    public async Task InitializeAsync(TrackDetailsNav nav, CancellationToken ct = default)
    {
        Nav = nav;
        Error = null;
        IsBusy = true;
        Track = null;

        try
        {
            var resp = await _tracks.GetByIdAsync(nav.TrackId, ct);
            if (!resp.Success || resp.Data is null)
            {
                Error = resp.Message ?? "Track not found.";
                return;
            }

            Track = resp.Data;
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
    private async Task PlayAsync(CancellationToken ct = default)
    {
        if (Track is null) return;

        // Keep your current behavior (you already have this method)
        await _queue.PlaySingleAsync(Track, ct);
    }

    [RelayCommand]
    private void Back() => RequestClose?.Invoke();
}