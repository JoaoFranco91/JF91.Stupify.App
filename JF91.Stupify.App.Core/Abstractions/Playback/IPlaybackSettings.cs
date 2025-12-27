using System.ComponentModel;
using JF91.Stupify.App.Core.Enums;

namespace JF91.Stupify.App.Core.Abstractions.Playback;

public interface IPlaybackSettings : INotifyPropertyChanged
{
    SleepTimerOption SleepTimer { get; set; }
}