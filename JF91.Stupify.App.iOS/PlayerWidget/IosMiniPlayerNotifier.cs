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

    // ✅ guards against brief backend “0..2..0” glitches
    private int? _lastTrackId;
    private double _lastSentPos;
    private DateTime _lastUserSeekUtc = DateTime.MinValue;

    public void MarkUserSeek()
    {
        _lastUserSeekUtc = DateTime.UtcNow;
    }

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

            var duration = Math.Max(0, engine.DurationSeconds);
            var position = Math.Max(0, engine.PositionSeconds);

            // ✅ Stabilize position: never let it jump back to 0 for same track
            if (_lastTrackId == track.Id)
            {
                var allowBackward = (DateTime.UtcNow - _lastUserSeekUtc).TotalSeconds < 2.5;

                // If backend temporarily reports smaller values, ignore it
                if (!allowBackward && position + 2 < _lastSentPos)
                    position = (int)Math.Round(_lastSentPos);

                // Extra hard guard: on pause/seek transitions iOS is super sensitive to "0"
                if (position == 0 && _lastSentPos > 2)
                    position = (int)Math.Round(_lastSentPos);
            }
            else
            {
                _lastTrackId = track.Id;
                _lastSentPos = 0;
            }

            _lastSentPos = position;

            var center = MPNowPlayingInfoCenter.DefaultCenter;

            // Reuse existing dictionary if possible
            var existing = center.ValueForKey(NowPlayingKeys.NowPlayingInfoKey) as NSDictionary;
            var info = existing != null ? new NSMutableDictionary(existing) : new NSMutableDictionary();

            info[NowPlayingKeys.Title]  = new NSString(string.IsNullOrWhiteSpace(track.Title)  ? "Unknown title"  : track.Title);
            info[NowPlayingKeys.Artist] = new NSString(string.IsNullOrWhiteSpace(track.Artist) ? "Unknown artist" : track.Artist);

            info[NowPlayingKeys.PlaybackDuration] = NSNumber.FromDouble(duration);

            // ✅ These two drive the seekbar UI
            info[NowPlayingKeys.ElapsedPlaybackTime] = NSNumber.FromDouble(Math.Min(position, duration));
            info[NowPlayingKeys.PlaybackRate]        = NSNumber.FromFloat(engine.IsPlaying ? 1f : 0f);

            // ✅ Critical: prevents iOS from "resetting" elapsed time when paused/seeking
            info[NowPlayingKeys.DefaultPlaybackRate] = NSNumber.FromFloat(1f);

            // artwork (optional)
            var artwork = TryGetArtwork();
            if (artwork != null)
                info[NowPlayingKeys.Artwork] = artwork;

            // Apply nowPlayingInfo
            center.SetValueForKey(info, NowPlayingKeys.NowPlayingInfoKey);

            // ✅ Also set PlaybackState (Playing/Paused) so iOS doesn't treat it as stopped.
            // MPNowPlayingPlaybackState: 0 Unknown, 1 Playing, 2 Paused, 3 Stopped, 4 Interrupted
            var playbackState =  engine.IsPlaying ? 1 : 2;
            center.SetValueForKey(NSNumber.FromInt32(playbackState), NowPlayingKeys.PlaybackStateKey);

            // enable/disable next/prev
            var canNav = queue.Items.Count > 1;
            MPRemoteCommandCenter.Shared.NextTrackCommand.Enabled = canNav;
            MPRemoteCommandCenter.Shared.PreviousTrackCommand.Enabled = canNav;
        });
    }


    public void Hide()
    {
        UIApplication.SharedApplication.BeginInvokeOnMainThread(() =>
        {
            try
            {
                var center = MPNowPlayingInfoCenter.DefaultCenter;
                center.SetValueForKey(null, NowPlayingKeys.NowPlayingInfoKey);

                var remote = MPRemoteCommandCenter.Shared;
                remote.PlayCommand.Enabled = false;
                remote.PauseCommand.Enabled = false;
                remote.TogglePlayPauseCommand.Enabled = false;
                remote.NextTrackCommand.Enabled = false;
                remote.PreviousTrackCommand.Enabled = false;
                remote.StopCommand.Enabled = false;
                remote.ChangePlaybackPositionCommand.Enabled = false;

                try { UIApplication.SharedApplication.EndReceivingRemoteControlEvents(); } catch { }
            }
            catch { }
        });
    }

    private MPMediaItemArtwork? TryGetArtwork()
    {
        try
        {
            var img = UIImage.FromBundle("logo_player");
            if (img == null) return null;
            return new MPMediaItemArtwork(img.Size, _ => img);
        }
        catch
        {
            return null;
        }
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
        remote.PlayCommand.Enabled = true;
        remote.PauseCommand.Enabled = true;

        remote.ChangePlaybackPositionCommand.Enabled = true;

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

        // ✅ Seekbar drag handler
        remote.ChangePlaybackPositionCommand.AddTarget((MPRemoteCommandEvent e) =>
        {
            TryFire(async () =>
            {
                if (e is MPChangePlaybackPositionCommandEvent pos)
                {
                    // mark so we allow backward jumps
                    MarkUserSeek();

                    var engine = AppServices.GetRequired<IPlaybackEngine>();
                    await engine.SeekAsync((int)Math.Round(pos.PositionTime));

                    // ✅ push once immediately after seek
                    ShowOrUpdate();
                }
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