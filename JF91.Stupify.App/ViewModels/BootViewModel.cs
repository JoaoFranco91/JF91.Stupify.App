using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class BootViewModel : ViewModelBase
{
    private readonly AuthSession _session;
    private readonly INavigationService _nav;
    private readonly PlaybackResumeService _resume;
    private readonly PlaybackReporter _reporter;
    private readonly IPlaybackEngine _player;
    private readonly IPlayerViewModelFactory _playerFactory;
    private readonly IDeepLinkRouter _deepLinks;

    private bool _started;

    public BootViewModel(
        AuthSession session,
        INavigationService nav,
        PlaybackResumeService resume,
        PlaybackReporter reporter,
        IPlaybackEngine player,
        IPlayerViewModelFactory playerFactory,
        IDeepLinkRouter deepLinks)
    {
        _session = session;
        _nav = nav;
        _resume = resume;
        _reporter = reporter;
        _player = player;
        _playerFactory = playerFactory;
        _deepLinks = deepLinks;
    }

    public void Start()
    {
        if (_started) return;
        _started = true;

        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                var ok = await _session.TryAutoLoginAsync();
                if (!ok)
                {
                    _nav.NavigateTo<LoginViewModel>();
                    return;
                }

                // Navigate to Shell
                _nav.NavigateTo<ShellViewModel>();

                // Start Shell initialization (your method)
                if (_nav.CurrentViewModel is ShellViewModel shell)
                    shell.Start();
                
                // ✅ NEW: in case a deep link was received before shell existed
                await _deepLinks.TryProcessPendingAsync();

                // Start reporter
                _reporter.Start();

                // Resume
                var (track, resume) = await _resume.GetResumeAsync();

                if (track is not null && resume is not null)
                {
                    // restore position without forcing play
                    await _player.SetCurrentAsync(track, resume.PositionSeconds);

                    if (resume.IsPlaying)
                        await _player.PlayAsync(track);

                    var autoOpenPlayer = false;
                    if (autoOpenPlayer)
                    {
                        var playerVm = _playerFactory.Create(track);
                        _nav.NavigateTo(playerVm);
                        playerVm.SetTrack(track);
                    }
                }
            }
            catch
            {
                _nav.NavigateTo<LoginViewModel>();
            }
        }, DispatcherPriority.Background);
    }
    
    [RelayCommand]
    private async Task LogoutAsync()
    {
        await _reporter.FlushAsync();
        await _session.LogoutAsync();
        _nav.NavigateTo<LoginViewModel>();
    }
}