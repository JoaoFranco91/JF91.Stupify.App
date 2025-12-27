using System;
using System.Threading;
using System.Threading.Tasks;
using Android.Content;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Playback;
using JF91.Stupify.App.Core.Enums;

namespace JF91.Stupify.App.Android.Playback;

public sealed class AndroidPlaybackSettingsStore : IPlaybackSettingsStore
{
    private const string PrefName = "stupify_playback";
    private const string KeyShuffle = "shuffle";
    private const string KeyRepeat = "repeat_mode"; // int

    private readonly ISharedPreferences _prefs;

    public AndroidPlaybackSettingsStore(Context context)
    {
        _prefs = context.GetSharedPreferences(PrefName, FileCreationMode.Private)!;
    }

    public Task<PlaybackSettingsDto> GetAsync(CancellationToken ct = default)
    {
        var shuffle = _prefs.GetBoolean(KeyShuffle, false);
        var repeatInt = _prefs.GetInt(KeyRepeat, (int)RepeatMode.Off);

        // clamp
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
        _prefs.Edit()!
            .PutBoolean(KeyShuffle, settings.ShuffleEnabled)
            .PutInt(KeyRepeat, (int)settings.RepeatMode)
            .Commit();

        return Task.CompletedTask;
    }
}