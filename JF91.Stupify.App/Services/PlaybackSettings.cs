using CommunityToolkit.Mvvm.ComponentModel;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Enums;

namespace JF91.Stupify.App.Services;

public sealed partial class PlaybackSettings : ObservableObject, IPlaybackSettings
{
    [ObservableProperty] private SleepTimerOption _sleepTimer = SleepTimerOption.Off;
}