using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Favorite;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Enums;
using JF91.Stupify.App.Infrastructure.Sharing;

namespace JF91.Stupify.App.ViewModels;



public sealed partial class PlayerViewModel : ViewModelBase
{
    private CancellationTokenSource? _trackSyncCts;
    private CancellationTokenSource? _sleepTimerCts;
    
    private readonly IPlaybackEngine _player;
    private readonly IFavoritesApi _favorites;
    private readonly INavigationService _nav;
    private readonly IPlaybackQueue _queue;
    private readonly IPlaybackSettings _settings;
    private readonly IPlaylistTrackMembership _playlistMembership;
    private readonly IPlayerSheetActions _sheetActions;
    private readonly IShareService _share;
    private readonly IFavoritesRefreshBus _favoritesBus;

    [ObservableProperty] private TrackDto? _track;
    [ObservableProperty] private bool _isFavorite;
    [ObservableProperty] private bool _isInQueue;
    [ObservableProperty] private bool _isInAnyPlaylist;
    
    [ObservableProperty] private string? _error;
    [ObservableProperty] private bool _showBack = true;
    
    [ObservableProperty] private SleepTimerOption _sleepTimer = SleepTimerOption.Off;

    // Seek state
    [ObservableProperty] private int _seekSeconds;
    private bool _isSeeking;    

    public bool IsPlaying => _player.IsPlaying;

    public string PlayPauseText => IsPlaying 
        ? "Pause" 
        : "Play";
    
    // icon glyph (FontAwesome)
    public string PlayPauseIcon => _player.IsPlaying 
        ? "\uf04c" /* pause */
        : "\uf04b" /* play */;
    
    // public string FavoriteText => IsFavorite ? "Unfavorite" : "Favorite"; // Should this be removed?

    public int PositionSeconds => _player.PositionSeconds;
    public int DurationSeconds => _player.DurationSeconds;

    public bool CanSeek => DurationSeconds > 0;
    public bool HasError => !string.IsNullOrWhiteSpace(Error);

    public string PositionText => FormatTime(PositionSeconds);
    public string DurationText => DurationSeconds > 0 ? FormatTime(DurationSeconds) : "--:--";
    
    // ===== Brushes (gold when true, grey when false) =====
    public IBrush PlaylistIndicatorBrush => IsInAnyPlaylist ? BrushGold : BrushMuted;
    public IBrush FavoriteIndicatorBrush => IsFavorite ? BrushGold : BrushMuted;
    public IBrush QueueIndicatorBrush => IsInQueue ? BrushGold : BrushMuted;

    public IBrush ShuffleBrush => _queue.ShuffleEnabled ? BrushGold : BrushMuted;

    public bool IsTimerActive => SleepTimer != SleepTimerOption.Off;
    public IBrush TimerBrush => IsTimerActive ? BrushGold : BrushMuted;

    // ===== Mode button (3-state): RepeatAll / RepeatOne / Shuffle =====
    // Rule: if ShuffleEnabled -> mode is Shuffle; else RepeatMode decides.
    public string ModeIconGlyph =>
        _queue.RepeatMode == RepeatMode.Off 
            ? "\uf340" 
            : _queue.RepeatMode == RepeatMode.One ? "\uf365" : // repeat-1 (FontAwesome: repeat-1)
        "\uf021"; // repeat (Repeat All)

    public string ModeText =>
        _queue.RepeatMode == RepeatMode.Off 
            ? "No Repeat" 
            : _queue.RepeatMode == RepeatMode.One 
                ? "Repeat 1" 
                : "Repeat All";

    public IBrush ModeBrush => (_queue.RepeatMode != RepeatMode.Off) 
        ? BrushGold 
        : BrushMuted;

    private IBrush BrushGold => GetBrush("BrushGold");
    private IBrush BrushMuted => GetBrush("BrushMuted");

    public PlayerViewModel(
        IPlaybackEngine player, 
        IFavoritesApi favorites, 
        INavigationService nav, 
        IPlaybackQueue queue,
        IPlaybackSettings settings,
        IPlaylistTrackMembership playlistMembership,
        IPlayerSheetActions sheetActions,
        IShareService share,
        IFavoritesRefreshBus favoritesBus)
    {
        _player = player;
        _favorites = favorites;
        _nav = nav;
        _queue = queue;
        _settings = settings;
        _playlistMembership = playlistMembership;
        _sheetActions = sheetActions;
        _share = share;
        _favoritesBus = favoritesBus;

        if (_player is INotifyPropertyChanged npc)
        {
            npc.PropertyChanged += OnPlayerPropertyChanged;
        }
        
        if (_queue is INotifyPropertyChanged qpc)
        {
            qpc.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(IPlaybackQueue.RepeatMode))
                {
                    OnPropertyChanged(nameof(ModeIconGlyph));
                    OnPropertyChanged(nameof(ModeText));
                    OnPropertyChanged(nameof(ModeBrush));
                }

                if (e.PropertyName == nameof(IPlaybackQueue.ShuffleEnabled))
                {
                    OnPropertyChanged(nameof(ShuffleBrush));
                }
            };
        }

        
        _player.PlaybackFailed += (_, ex) =>
        {
            // Keep your VM’s Error for UI
            Error = ex.Message;
            OnPropertyChanged(nameof(HasError));
        };
        
        _player.TrackChanged += (_, __) =>
        {
            Dispatcher.UIThread.Post(async () =>
            {
                try
                {
                    await SyncFromEngineCurrentAsync();
                }
                catch (Exception ex)
                {
                    // log or set Error, up to you
                    System.Diagnostics.Debug.WriteLine(ex);
                }
            });
        };

        // Keep queue-related UI updated
        _queue.QueueChanged += (_, __) =>
        {
            UpdateIsInQueue();
            RaiseIndicatorBrushes();
        };
        
        if (_settings is INotifyPropertyChanged spc)
        {
            spc.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(IPlaybackSettings.SleepTimer))
                {
                    SleepTimer = _settings.SleepTimer;
                    OnPropertyChanged(nameof(IsTimerActive));
                    OnPropertyChanged(nameof(TimerBrush));
                }
            };
        }

        // Playlist membership badge updates
        _playlistMembership.Changed += (_, __) =>
        {
            UpdateIsInAnyPlaylist();
            OnPropertyChanged(nameof(PlaylistIndicatorBrush));
        };

        // If repeat/shuffle changes, update bindings
        PropertyChanged += (_, e) =>
        {
            // no-op; you already use observable props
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
            OnPropertyChanged(nameof(PlayPauseIcon));
        }

        if (e.PropertyName == nameof(IPlaybackEngine.Current))
        {
            OnPropertyChanged(nameof(DurationSeconds));
            OnPropertyChanged(nameof(DurationText));
            OnPropertyChanged(nameof(CanSeek));
            
            _ = Dispatcher.UIThread.InvokeAsync(async () =>
            {
                await SyncFromEngineCurrentAsync();
            });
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
            // IMPORTANT: Only play if engine isn't already on it AND queue isn't already driving playback
            // Do NOT auto-play here unless engine is not already on this track.
            if (_player.Current?.Id != track.Id && _queue.CurrentTrack?.Id == null)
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
            
            UpdateIsInQueue();
            UpdateIsInAnyPlaylist();
            RaiseIndicatorBrushes();

            //OnPropertyChanged(nameof(FavoriteText)); // Should this be removed?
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
            {
                IsFavorite = resp.Data.IsFavorite;
                
                // 🔔 Notify the app (Library + Favorites) like TrackRowViewModel does
                _favoritesBus.PublishFavoriteChanged(Track.Id, IsFavorite);
            }
            else
            {
                Error = resp.Message;
            }
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
        finally
        {
            OnPropertyChanged(nameof(IsFavorite));
            // OnPropertyChanged(nameof(FavoriteText)); // Should this be removed?
            OnPropertyChanged(nameof(FavoriteIndicatorBrush));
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
    private async Task PreviousAsync(CancellationToken ct = default)
        => await _queue.PreviousAsync(ct);

    [RelayCommand]
    private async Task NextAsync(CancellationToken ct = default)
        => await _queue.NextAsync(ct);

    [RelayCommand]
    private void Back() => _nav.GoBack();
    
    [RelayCommand]
    private async Task OpenAddToPlaylistAsync(CancellationToken ct = default)
    {
        if (Track is null) return;
        await _sheetActions.OpenAddToPlaylistAsync(Track, ct);
    }
    
    [RelayCommand]
    private void ToggleQueue()
    {
        if (Track is null) return;

        if (IsInQueue)
            _queue.RemoveTrack(Track.Id);
        else
            _queue.EnqueueLast(Track);

        UpdateIsInQueue();
        OnPropertyChanged(nameof(QueueIndicatorBrush));
    }
    
    // ===== b) Shuffle icon =====
    [RelayCommand]
    private void ToggleShuffle()
    {
        _queue.ToggleShuffle();

        OnPropertyChanged(nameof(ShuffleBrush));
        OnPropertyChanged(nameof(ModeIconGlyph));
        OnPropertyChanged(nameof(ModeText));
        OnPropertyChanged(nameof(ModeBrush));
    }
    
    // ===== d2) Bottom Mode button: cycle RepeatAll -> RepeatOne -> Off -> RepeatAll ... =====
    [RelayCommand]
    private void CyclePlaybackMode()
    {
        // 3 states:
        // 1) RepeatAll (RepeatMode.All)
        // 2) RepeatOne (RepeatMode.One)
        // 3) Off (RepeatMode.Off)
        if (_queue.RepeatMode == RepeatMode.Off) _queue.RepeatMode = RepeatMode.One;
        else if (_queue.RepeatMode == RepeatMode.One) _queue.RepeatMode = RepeatMode.All;
        else _queue.RepeatMode = RepeatMode.Off;

        OnPropertyChanged(nameof(ModeIconGlyph));
        OnPropertyChanged(nameof(ModeText));
        OnPropertyChanged(nameof(ModeBrush));
    }
    
    // ===== c) Sleep timer =====
    [RelayCommand]
    private void SetSleepTimer(SleepTimerOption option)
    {
        SleepTimer = option;
        _settings.SleepTimer = option;

        CancelSleepTimerInternal();

        if (option == SleepTimerOption.Off)
        {
            OnPropertyChanged(nameof(IsTimerActive));
            OnPropertyChanged(nameof(TimerBrush));
            return;
        }

        if (option == SleepTimerOption.EndOfTrack)
        {
            // Queue will consume this on PlaybackEnded and stop auto-advance.
            OnPropertyChanged(nameof(IsTimerActive));
            OnPropertyChanged(nameof(TimerBrush));
            return;
        }

        var minutes = option switch
        {
            SleepTimerOption.Minutes5 => 5,
            SleepTimerOption.Minutes10 => 10,
            SleepTimerOption.Minutes15 => 15,
            SleepTimerOption.Minutes30 => 30,
            SleepTimerOption.Minutes45 => 45,
            SleepTimerOption.Hours1 => 60,
            _ => 0
        };

        if (minutes <= 0)
        {
            SleepTimer = SleepTimerOption.Off;
            _settings.SleepTimer = SleepTimerOption.Off;

            OnPropertyChanged(nameof(IsTimerActive));
            OnPropertyChanged(nameof(TimerBrush));
            return;
        }

        _sleepTimerCts = new CancellationTokenSource();
        var ct = _sleepTimerCts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(minutes), ct);
                if (ct.IsCancellationRequested) return;

                // IMPORTANT: Pause, don't Stop, so user can resume at same position.
                await _player.PauseAsync(ct);

                Dispatcher.UIThread.Post(() =>
                {
                    SleepTimer = SleepTimerOption.Off;
                    _settings.SleepTimer = SleepTimerOption.Off;

                    OnPropertyChanged(nameof(IsTimerActive));
                    OnPropertyChanged(nameof(TimerBrush));
                });
            }
            catch { /* ignore */ }
        }, ct);

        OnPropertyChanged(nameof(IsTimerActive));
        OnPropertyChanged(nameof(TimerBrush));
    }
    
    private void CancelSleepTimerInternal()
    {
        try { _sleepTimerCts?.Cancel(); } catch { }
        try { _sleepTimerCts?.Dispose(); } catch { }
        _sleepTimerCts = null;
    }
    
    // ===== d3) Create playlist =====
    [RelayCommand]
    private async Task CreatePlaylistAsync(CancellationToken ct = default)
    {
        if (Track is null) return;
        await _sheetActions.OpenCreatePlaylistAsync(Track, ct);
    }
    
    // ===== d1) Share =====
    [RelayCommand]
    private async Task ShareAsync(CancellationToken ct = default)
    {
        if (Track is null) return;

        var msg = ShareLinkBuilder.TrackMessage(Track.Id, $"🎵 Listen on Stupify: {Track.Title}");
        await _share.ShareTextAsync(msg, title: $"Share {Track.Title}", ct);
    }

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
    
    private async Task SyncFromEngineCurrentAsync()
    {
        var cur = _player.Current;
        if (cur is null) return;

        // avoid re-running if same track
        if (Track?.Id == cur.Id) return;

        // cancel any in-flight favorite call for previous track
        _trackSyncCts?.Cancel();
        _trackSyncCts?.Dispose();
        _trackSyncCts = new CancellationTokenSource();
        var ct = _trackSyncCts.Token;

        Track = cur;

        // reset UI state that depends on track
        Error = null;
        OnPropertyChanged(nameof(HasError));

        // update seek UI to match new track
        _isSeeking = false;
        SeekSeconds = _player.PositionSeconds;

        // refresh favorite state for the NEW track
        try
        {
            var fav = await _favorites.IsFavoriteAsync(cur.Id, ct);
            if (!ct.IsCancellationRequested && fav.Success && fav.Data != null)
                IsFavorite = fav.Data.IsFavorite;
        }
        catch
        {
            // swallow — don’t break player UI
        }

        //OnPropertyChanged(nameof(FavoriteText)); Should this be removed?
        
        // Queue + playlist membership
        UpdateIsInQueue();
        UpdateIsInAnyPlaylist();
        RaiseIndicatorBrushes();
    }
    
    // ===== Sync helpers =====

    private void UpdateIsInQueue()
        => IsInQueue = Track != null && _queue.ContainsTrack(Track.Id);

    private void UpdateIsInAnyPlaylist()
        => IsInAnyPlaylist = Track != null && _playlistMembership.ContainsTrack(Track.Id);

    private void RaiseIndicatorBrushes()
    {
        OnPropertyChanged(nameof(PlaylistIndicatorBrush));
        OnPropertyChanged(nameof(FavoriteIndicatorBrush));
        OnPropertyChanged(nameof(QueueIndicatorBrush));
    }
    
    private static IBrush GetBrush(string key)
    {
        var app = Application.Current;
        if (app is null) return Brushes.Gray;

        var theme = app.ActualThemeVariant;
        if (app.TryFindResource(key, theme, out var value) && value is IBrush b)
            return b;

        return Brushes.Gray;
    }
}