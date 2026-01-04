using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class NowPlayingViewModel : ObservableObject
{
    private readonly IPlaybackEngine _player;
    private readonly IPlaybackQueue _queue;

    // --- Mini-player seek state ---
    private bool _isMiniSeeking;

    [ObservableProperty]
    private int _miniSeekSeconds;

    public bool HasTrack => _player.Current is not null;
    public bool IsPlaying => _player.IsPlaying;

    public string Title => _player.Current?.Title ?? "Nothing playing";

    public string Subtitle => _player.Current is null
        ? "Pick a track"
        : _player.Current.Artist;

    public int DurationSeconds => _player.DurationSeconds;
    public int PositionSeconds => _player.PositionSeconds;

    public bool CanSeek => DurationSeconds > 0;

    public string PositionText => FormatTime(PositionSeconds);

    // FontAwesome glyph (Solid): play / pause
    public string PlayPauseIcon => _player.IsPlaying
        ? "\uf04c" // pause
        : "\uf04b"; // play

    public NowPlayingViewModel(
        IPlaybackEngine player,
        IPlaybackQueue queue)
    {
        _player = player;
        _queue = queue;

        if (_player is INotifyPropertyChanged npc)
            npc.PropertyChanged += OnPlayerPropertyChanged;

        // Initialize slider to current position on startup
        SyncMiniSeekFromEngine(force: true);
    }

    [RelayCommand]
    private async Task ToggleAsync()
    {
        try
        {
            if (_player.Current is null) return;
            await _player.TogglePauseAsync();
        }
        catch
        {
            // best effort: mini-player should never crash UI
        }
    }

    [RelayCommand]
    private async Task NextAsync()
    {
        try
        {
            await _queue.NextAsync();
        }
        catch
        {
            // ignore
        }
    }

    [RelayCommand]
    private async Task PreviousAsync()
    {
        try
        {
            await _queue.PreviousAsync();
        }
        catch
        {
            // ignore
        }
    }

    private void OnPlayerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Engine may raise from a background thread.
        // Always marshal UI updates.
        Dispatcher.UIThread.Post(() =>
        {
            switch (e.PropertyName)
            {
                case nameof(IPlaybackEngine.Current):
                    // Track changed -> cancel any drag and snap slider to new track
                    _isMiniSeeking = false;
                    RaiseAll();
                    SyncMiniSeekFromEngine(force: true);
                    break;

                case nameof(IPlaybackEngine.IsPlaying):
                    OnPropertyChanged(nameof(IsPlaying));
                    OnPropertyChanged(nameof(PlayPauseIcon));
                    break;

                case nameof(IPlaybackEngine.PositionSeconds):
                    OnPropertyChanged(nameof(PositionSeconds));
                    OnPropertyChanged(nameof(PositionText));
                    SyncMiniSeekFromEngine();
                    break;

                case nameof(IPlaybackEngine.DurationSeconds):
                    OnPropertyChanged(nameof(DurationSeconds));
                    OnPropertyChanged(nameof(CanSeek));
                    break;
            }
        }, DispatcherPriority.Background);
    }

    private void RaiseAll()
    {
        OnPropertyChanged(nameof(HasTrack));
        OnPropertyChanged(nameof(IsPlaying));
        OnPropertyChanged(nameof(PlayPauseIcon));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(PositionSeconds));
        OnPropertyChanged(nameof(PositionText));
        OnPropertyChanged(nameof(DurationSeconds));
        OnPropertyChanged(nameof(CanSeek));
    }

    private static string FormatTime(int sec)
    {
        sec = Math.Max(0, sec);
        var ts = TimeSpan.FromSeconds(sec);
        return ts.Hours > 0 ? ts.ToString(@"h\:mm\:ss") : ts.ToString(@"m\:ss");
    }

    // Keep mini slider updated while playing (unless user is dragging)
    private void SyncMiniSeekFromEngine(bool force = false)
    {
        if (!force && _isMiniSeeking) return;
        MiniSeekSeconds = PositionSeconds;
    }

    // Called by view when user begins dragging
    public void BeginMiniSeek()
    {
        _isMiniSeeking = true;
        MiniSeekSeconds = PositionSeconds;
    }

    // Called by view when user releases slider (or clicks)
    public async Task CommitMiniSeekAsync()
    {
        if (!_isMiniSeeking) return;
        _isMiniSeeking = false;

        if (!CanSeek) return;

        try
        {
            var next = Math.Clamp(MiniSeekSeconds, 0, DurationSeconds);
            MiniSeekSeconds = next;

            await _player.SeekAsync(next);
        }
        catch
        {
            // ignore
        }
    }
}