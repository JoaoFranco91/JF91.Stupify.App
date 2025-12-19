using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls.Primitives;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Favorite;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class PlayerViewModel : ViewModelBase
{
    private readonly IPlaybackEngine _player;
    private readonly IFavoritesApi _favorites;
    private readonly INavigationService _nav;
    private readonly IPlaybackQueue _queue;

    [ObservableProperty] private TrackDto? _track;
    [ObservableProperty] private bool _isFavorite;
    [ObservableProperty] private string? _error;

    // Seek state
    [ObservableProperty] private int _seekSeconds;
    private bool _isSeeking;

    public bool IsPlaying => _player.IsPlaying;

    public string PlayPauseText => IsPlaying ? "Pause" : "Play";
    public string FavoriteText => IsFavorite ? "Unfavorite" : "Favorite";

    public int PositionSeconds => _player.PositionSeconds;
    public int DurationSeconds => _player.DurationSeconds;

    public bool CanSeek => DurationSeconds > 0;
    public bool HasError => !string.IsNullOrWhiteSpace(Error);

    public string PositionText => FormatTime(PositionSeconds);
    public string DurationText => DurationSeconds > 0 ? FormatTime(DurationSeconds) : "--:--";

    public PlayerViewModel(IPlaybackEngine player, IFavoritesApi favorites, INavigationService nav, IPlaybackQueue queue)
    {
        _player = player;
        _favorites = favorites;
        _nav = nav;
        _queue = queue;

        if (_player is INotifyPropertyChanged npc)
        {
            npc.PropertyChanged += OnPlayerPropertyChanged;
        }
        
        _player.PlaybackFailed += (_, ex) =>
        {
            // Keep your VM’s Error for UI
            Error = ex.Message;
            OnPropertyChanged(nameof(HasError));
        };
    }

    private void OnPlayerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IPlaybackEngine.PositionSeconds))
        {
            OnPropertyChanged(nameof(PositionSeconds));
            OnPropertyChanged(nameof(PositionText));

            // Keep slider following playback unless user is currently dragging
            if (!_isSeeking)
                SeekSeconds = PositionSeconds;
        }

        if (e.PropertyName == nameof(IPlaybackEngine.DurationSeconds))
        {
            OnPropertyChanged(nameof(DurationSeconds));
            OnPropertyChanged(nameof(DurationText));
            OnPropertyChanged(nameof(CanSeek));
        }

        if (e.PropertyName == nameof(IPlaybackEngine.IsPlaying))
        {
            OnPropertyChanged(nameof(IsPlaying));
            OnPropertyChanged(nameof(PlayPauseText));
        }

        if (e.PropertyName == nameof(IPlaybackEngine.Current))
        {
            OnPropertyChanged(nameof(DurationSeconds));
            OnPropertyChanged(nameof(DurationText));
            OnPropertyChanged(nameof(CanSeek));
        }
        
        if (e.PropertyName == nameof(IPlaybackEngine.LastError))
        {
            Error = _player.LastError?.Message;
            OnPropertyChanged(nameof(HasError)); // if you have it
        }
    }

    public async void SetTrack(TrackDto track)
    {
        Track = track;
        Error = null;

        try
        {
            // IMPORTANT:
            // Do NOT auto-play here unless engine is not already on this track.
            // The queue should decide what plays.
            if (_player.Current?.Id != track.Id)
            {
                // play as single if this Player was opened standalone
                await _queue.PlaySingleAsync(track);
            }

            // initialize seek slider
            SeekSeconds = _player.PositionSeconds;

            // favorite state
            var fav = await _favorites.IsFavoriteAsync(track.Id);
            if (fav.Success && fav.Data != null)
                IsFavorite = fav.Data.IsFavorite;

            OnPropertyChanged(nameof(HasError));
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            OnPropertyChanged(nameof(HasError));
        }
    }

    // Called by view when user begins dragging
    public void BeginSeek()
    {
        _isSeeking = true;
        // start from current position to avoid jumpy UI
        SeekSeconds = PositionSeconds;
    }

    // Called by view when user releases slider
    public async Task CommitSeekAsync()
    {
        if (!_isSeeking) return;
        _isSeeking = false;

        try
        {
            Error = null;
            OnPropertyChanged(nameof(HasError));

            await _player.SeekAsync(SeekSeconds);
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            OnPropertyChanged(nameof(HasError));
        }
    }

    [RelayCommand]
    private async Task TogglePlayAsync()
    {
        try
        {
            Error = null;
            OnPropertyChanged(nameof(HasError));

            await _player.TogglePauseAsync();
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            OnPropertyChanged(nameof(HasError));
        }
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync()
    {
        if (Track is null) return;

        try
        {
            Error = null;
            OnPropertyChanged(nameof(HasError));

            var resp = await _favorites.ToggleAsync(Track.Id);
            if (resp.Success && resp.Data != null)
                IsFavorite = resp.Data.IsFavorite;
            else
                Error = resp.Message;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
        finally
        {
            OnPropertyChanged(nameof(IsFavorite));
            OnPropertyChanged(nameof(FavoriteText));
            OnPropertyChanged(nameof(HasError));
        }
    }

    [RelayCommand]
    private async Task RetryAsync()
    {
        if (Track is null) return;

        try
        {
            Error = null;
            OnPropertyChanged(nameof(HasError));

            // Keep last slider position if user moved it, otherwise current engine pos
            var start = SeekSeconds > 0 ? SeekSeconds : PositionSeconds;

            // Most reliable "retry": reload + play then seek
            await _player.PlayAsync(Track);
            if (start > 0)
                await _player.SeekAsync(start);
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            OnPropertyChanged(nameof(HasError));
        }
    }
    
    [RelayCommand]
    private async Task NextAsync()
    {
        await _queue.NextAsync();
    }

    [RelayCommand]
    private async Task PreviousAsync()
    {
        await _queue.PreviousAsync();
    }

    [RelayCommand]
    private void Back() => _nav.GoBack();

    private static string FormatTime(int seconds)
    {
        if (seconds < 0) seconds = 0;
        var ts = TimeSpan.FromSeconds(seconds);
        if (ts.TotalHours >= 1)
            return $"{(int)ts.TotalHours}:{ts.Minutes:00}:{ts.Seconds:00}";
        return $"{ts.Minutes:00}:{ts.Seconds:00}";
    }
    
    public async Task SeekRelativeAsync(int deltaSeconds, CancellationToken ct = default)
    {
        var next = Math.Max(0, PositionSeconds + deltaSeconds);
        await _player.SeekAsync(next, ct);
    }
}