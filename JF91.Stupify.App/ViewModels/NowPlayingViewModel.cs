using System;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class NowPlayingViewModel : ObservableObject
{
    private readonly IPlaybackEngine _player;
    private readonly INavigationService _nav;
    private readonly IPlayerViewModelFactory _playerFactory;
    private readonly IPlaybackQueue _queue;

    public NowPlayingViewModel(IPlaybackEngine player, INavigationService nav, IPlayerViewModelFactory playerFactory, IPlaybackQueue queue)
    {
        _player = player;
        _nav = nav;
        _playerFactory = playerFactory;
        _queue = queue;

        if (_player is INotifyPropertyChanged npc)
        {
            npc.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(IPlaybackEngine.Current) ||
                    e.PropertyName == nameof(IPlaybackEngine.IsPlaying) ||
                    e.PropertyName == nameof(IPlaybackEngine.PositionSeconds)||
                    e.PropertyName == nameof(IPlaybackEngine.DurationSeconds))
                {
                    OnPropertyChanged(nameof(Title));
                    OnPropertyChanged(nameof(Subtitle));
                    OnPropertyChanged(nameof(HasTrack));
                    OnPropertyChanged(nameof(PositionText));
                    OnPropertyChanged(nameof(IsPlaying));
                    
                    OnPropertyChanged(nameof(DurationSeconds));
                    OnPropertyChanged(nameof(PositionSeconds));
                    OnPropertyChanged(nameof(CanSeek));

                    SyncMiniSeekFromEngine();
                }
            };
        }
    }

    public bool HasTrack => _player.Current is not null;
    public bool IsPlaying => _player.IsPlaying;

    public string Title => _player.Current?.Title ?? "Nothing playing";
    public string Subtitle
        => _player.Current is null
            ? "Pick a track"
            : $"{_player.Current.Artist}";

    public string PositionText => FormatTime(_player.PositionSeconds);
    
    // --- Mini-player seek state ---
    private bool _isMiniSeeking;

    [ObservableProperty]
    private int _miniSeekSeconds;

    public int DurationSeconds => _player.DurationSeconds;
    public int PositionSeconds => _player.PositionSeconds;

    public bool CanSeek => DurationSeconds > 0;

    [RelayCommand]
    private async Task ToggleAsync()
    {
        if (_player.Current is null) return;
        await _player.TogglePauseAsync();
    }

    // OBSOLETE: Remove once it's possible
    [RelayCommand]
    private void OpenPlayer()
    {
        // var t = _player.Current;
        // if (t is null) return;
        //
        // var vm = _playerFactory.Create(t);
        // _nav.NavigateTo(vm);

        // optional: ensure vm loads fav state etc even if already playing
        //vm.SetTrack(t);
    }
    
    [RelayCommand] private async Task NextAsync() => await _queue.NextAsync();
    [RelayCommand] private async Task PreviousAsync() => await _queue.PreviousAsync();

    private static string FormatTime(int sec)
    {
        sec = Math.Max(0, sec);
        var ts = TimeSpan.FromSeconds(sec);
        return ts.Hours > 0 ? ts.ToString(@"h\:mm\:ss") : ts.ToString(@"m\:ss");
    }
    
    // Keep mini slider updated while playing (unless user is dragging)
    private void SyncMiniSeekFromEngine()
    {
        if (_isMiniSeeking) return;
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

        // clamp
        var next = Math.Max(0, Math.Min(MiniSeekSeconds, DurationSeconds));
        MiniSeekSeconds = next;

        await _player.SeekAsync(next);
    }
}