using System;
using System.Threading;
using System.Threading.Tasks;
using Foundation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Playback;
using JF91.Stupify.App.Core.Enums;

namespace JF91.Stupify.App.iOS.Playback;

public sealed class IosPlaybackSettingsStore : IPlaybackSettingsStore
{
    private const string KeyShuffle = "stupify.playback.shuffle";
    private const string KeyRepeat = "stupify.playback.repeat"; // int

    public Task<PlaybackSettingsDto> GetAsync(CancellationToken ct = default)
    {
        var shuffle = NSUserDefaults.StandardUserDefaults.BoolForKey(KeyShuffle);
        var repeatInt = (int)NSUserDefaults.StandardUserDefaults.IntForKey(KeyRepeat);

        var repeat = Enum.IsDefined(typeof(RepeatMode), repeatInt)
            ? (RepeatMode)repeatInt
            : RepeatMode.Off;

        return Task.FromResult(new PlaybackSettingsDto
        {
            ShuffleEnabled = shuffle,
            RepeatMode = repeat
        });
    }

    public Task SaveAsync(PlaybackSettingsDto settings, CancellationToken ct = default)
    {
        NSUserDefaults.StandardUserDefaults.SetBool(settings.ShuffleEnabled, KeyShuffle);
        NSUserDefaults.StandardUserDefaults.SetInt((nint)settings.RepeatMode, KeyRepeat);
        NSUserDefaults.StandardUserDefaults.Synchronize();
        return Task.CompletedTask;
    }
}