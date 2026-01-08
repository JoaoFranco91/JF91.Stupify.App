using System;
using System.Threading.Tasks;
using AVFoundation;
using Foundation;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.Playback;
using MediaPlayer;
using UIKit;

namespace JF91.Stupify.App.iOS.PlayerWidget;

public sealed class IosMiniPlayerNotifier : IMiniPlayerNotifier
{
    private bool _configured;
    private bool _remoteHandlersRegistered;

    public void ShowOrUpdate()
    {
        var engine = AppServices.GetRequired<IPlaybackEngine>();
        var queue  = AppServices.GetRequired<IPlaybackQueue>();

        var track = engine.Current;
        if (track is null)
        {
            Hide();
            return;
        }

        UIApplication.SharedApplication.BeginInvokeOnMainThread(() =>
        {
            EnsureAudioSession();
            EnsureRemoteCommandsRegistered();

            var info = new NSMutableDictionary();

            // ✅ Xamarin.iOS keys
            info[MPMediaItem.TitleProperty] =
                new NSString(string.IsNullOrWhiteSpace(track.Title) ? "Unknown title" : track.Title);

            info[MPMediaItem.ArtistProperty] =
                new NSString(string.IsNullOrWhiteSpace(track.Artist) ? "Unknown artist" : track.Artist);

            // Timing
            var duration = Math.Max(0, engine.DurationSeconds);
            var position = Math.Max(0, engine.PositionSeconds);

            // Push to system Now Playing (strongly-typed API in your binding)
            var center = MPNowPlayingInfoCenter.DefaultCenter;

            // Ensure NowPlaying object exists
            center.NowPlaying ??= new MPNowPlayingInfo(); // if constructor exists in your binding

            center.NowPlaying.Title  = string.IsNullOrWhiteSpace(track.Title) ? "Unknown title" : track.Title;
            center.NowPlaying.Artist = string.IsNullOrWhiteSpace(track.Artist) ? "Unknown artist" : track.Artist;

            // Duration + progress
            center.NowPlaying.PlaybackDuration = duration;

            // Your binding exposes "PlaybackProgress" (instead of ElapsedPlaybackTime)
            center.NowPlaying.PlaybackProgress = Math.Min(position, duration);

            // Playback rate (some bindings call it PlaybackRate, some call it Rate)
            // Try whichever exists in IntelliSense:
            center.NowPlaying.PlaybackRate = engine.IsPlaying ? 1f : 0f;
            // or: center.NowPlaying.Rate = engine.IsPlaying ? 1f : 0f;

            // enable/disable next/prev if you want
            var canNext = queue.Items.Count > 0;
            var canPrev = queue.Items.Count > 0;

            MPRemoteCommandCenter.Shared.NextTrackCommand.Enabled = canNext;
            MPRemoteCommandCenter.Shared.PreviousTrackCommand.Enabled = canPrev;
        });
    }

    public void Hide()
    {
        UIApplication.SharedApplication.BeginInvokeOnMainThread(() =>
        {
            try
            {
                var center = MPNowPlayingInfoCenter.DefaultCenter;
                center.NowPlaying = null;

                var remote = MPRemoteCommandCenter.Shared;
                remote.PlayCommand.Enabled = false;
                remote.PauseCommand.Enabled = false;
                remote.TogglePlayPauseCommand.Enabled = false;
                remote.NextTrackCommand.Enabled = false;
                remote.PreviousTrackCommand.Enabled = false;
                remote.StopCommand.Enabled = false;

                try { UIApplication.SharedApplication.EndReceivingRemoteControlEvents(); } catch { }
            }
            catch { }
        });
    }

    private void EnsureAudioSession()
    {
        if (_configured) return;

        try
        {
            var session = AVAudioSession.SharedInstance();
            session.SetCategory(AVAudioSessionCategory.Playback, AVAudioSessionCategoryOptions.AllowBluetooth, out _);
            session.SetActive(true, out _);
            _configured = true;
        }
        catch { }
    }

    private void EnsureRemoteCommandsRegistered()
    {
        if (_remoteHandlersRegistered) return;

        try { UIApplication.SharedApplication.BeginReceivingRemoteControlEvents(); } catch { }

        var remote = MPRemoteCommandCenter.Shared;

        remote.TogglePlayPauseCommand.Enabled = true;
        remote.TogglePlayPauseCommand.AddTarget((MPRemoteCommandEvent e) =>
        {
            TryFire(async () =>
            {
                var engine = AppServices.GetRequired<IPlaybackEngine>();
                await engine.TogglePauseAsync();
                ShowOrUpdate();
            });
            return MPRemoteCommandHandlerStatus.Success;
        });

        remote.NextTrackCommand.Enabled = true;
        remote.NextTrackCommand.AddTarget((MPRemoteCommandEvent e) =>
        {
            TryFire(async () =>
            {
                var queue = AppServices.GetRequired<IPlaybackQueue>();
                await queue.NextAsync();
                ShowOrUpdate();
            });
            return MPRemoteCommandHandlerStatus.Success;
        });

        remote.PreviousTrackCommand.Enabled = true;
        remote.PreviousTrackCommand.AddTarget((MPRemoteCommandEvent e) =>
        {
            TryFire(async () =>
            {
                var queue = AppServices.GetRequired<IPlaybackQueue>();
                await queue.PreviousAsync();
                ShowOrUpdate();
            });
            return MPRemoteCommandHandlerStatus.Success;
        });

        remote.StopCommand.Enabled = true;
        remote.StopCommand.AddTarget((MPRemoteCommandEvent e) =>
        {
            TryFire(async () =>
            {
                var engine = AppServices.GetRequired<IPlaybackEngine>();
                await engine.StopAsync();
                Hide();
            });
            return MPRemoteCommandHandlerStatus.Success;
        });

        remote.PlayCommand.Enabled = true;
        remote.PlayCommand.AddTarget((MPRemoteCommandEvent e) =>
        {
            TryFire(async () =>
            {
                var engine = AppServices.GetRequired<IPlaybackEngine>();
                if (!engine.IsPlaying)
                    await engine.TogglePauseAsync();
                ShowOrUpdate();
            });
            return MPRemoteCommandHandlerStatus.Success;
        });

        remote.PauseCommand.Enabled = true;
        remote.PauseCommand.AddTarget((MPRemoteCommandEvent e) =>
        {
            TryFire(async () =>
            {
                var engine = AppServices.GetRequired<IPlaybackEngine>();
                if (engine.IsPlaying)
                    await engine.TogglePauseAsync();
                ShowOrUpdate();
            });
            return MPRemoteCommandHandlerStatus.Success;
        });

        _remoteHandlersRegistered = true;
    }

    private static void TryFire(Func<Task> action)
    {
        _ = Task.Run(async () =>
        {
            try { await action(); }
            catch { }
        });
    }
}