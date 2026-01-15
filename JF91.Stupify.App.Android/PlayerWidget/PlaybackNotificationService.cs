using System;
using System.Threading;
using Android.App;
using Android.Media;
using AndroidContent = Android.Content;
using Android.OS;
using AndroidX.Core.App;
using Android.Support.V4.Media;
using Android.Support.V4.Media.Session;
using AndroidX.Core.Graphics.Drawable;
using Avalonia.Controls.Shapes;
using Avalonia.Platform;
using AndroidXMedia = AndroidX.Media.App;
using AndroidGraphics = Android.Graphics;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.App;
using JF91.Stupify.App.Core.Abstractions.Playback;

namespace JF91.Stupify.App.Android.PlayerWidget;

[Service(
    Exported = false,
    ForegroundServiceType = AndroidContent.PM.ForegroundService.TypeMediaPlayback
)]
public sealed class PlaybackNotificationService : Service
{
    private MediaSessionCompat? _mediaSession;
    
    public const string ChannelId = "stupify_playback";
    public const int NotificationId = 9001;

    public const string ActionUpdate = "stupify.action.UPDATE_NOTIFICATION";
    public const string ActionStop   = "stupify.action.STOP_NOTIFICATION";

    // Actions for the receiver
    public const string ActionPlayPause = "stupify.action.PLAY_PAUSE";
    public const string ActionNext      = "stupify.action.NEXT";
    public const string ActionPrev      = "stupify.action.PREV";
    public const string ActionExit      = "stupify.action.EXIT_APP";
    public const string ActionStopPlayback = "stupify.action.STOP_PLAYBACK";
    public const string ActionClose = "stupify.action.CLOSE";

    private Timer? _tickTimer;
    private bool _foregroundStarted;

    public override void OnCreate()
    {
        base.OnCreate();
        EnsureChannel();
        
        // _mediaSession ??= new MediaSessionCompat(this, "StupifySession")
        // {
        //     Active = true
        // };
        
        _mediaSession ??= new MediaSessionCompat(this, "StupifySession");

        // IMPORTANT: tell Android we handle transport controls
        _mediaSession.SetFlags(
            MediaSessionCompat.FlagHandlesMediaButtons |
            MediaSessionCompat.FlagHandlesTransportControls
        );

        // IMPORTANT: wire callbacks so system buttons work
        _mediaSession.SetCallback(new StupifyMediaSessionCallback(this));

        // We’ll set Active=true only when we actually have a track (in UpdateMediaSession)
        _mediaSession.Active = false;
    }

    public override IBinder? OnBind(AndroidContent.Intent? intent) => null;

    public override StartCommandResult OnStartCommand(AndroidContent.Intent? intent, StartCommandFlags flags, int startId)
    {
        var action = intent?.Action;

        // ✅ Stop playback + remove notification/service
        if (action == ActionStopPlayback)
        {
            TryStopPlayback();
            try { StopForeground(true); } catch { }
            try { StopSelf(); } catch { }
            return StartCommandResult.NotSticky;
        }

        // ✅ Stop notification/service only (hide)
        if (action == ActionStop)
        {
            try { StopForeground(true); } catch { }
            try { StopSelf(); } catch { }
            return StartCommandResult.NotSticky;
        }

        // ✅ Enter foreground safely (Android 14 can throw if not allowed)
        if (!_foregroundStarted)
        {
            try
            {
                StartForeground(NotificationId, BuildPlaceholderNotification());
                _foregroundStarted = true;
            }
            catch (global::Android.App.ForegroundServiceStartNotAllowedException)
            {
                // We're not allowed to start FGS in this state.
                // Best effort: stop to avoid crash loop.
                try { StopSelf(); } catch { }
                return StartCommandResult.NotSticky;
            }
            catch
            {
                try { StopSelf(); } catch { }
                return StartCommandResult.NotSticky;
            }
        }

        // ✅ 2) Update content (or decide to stop)
        var shouldStop = !TryUpdateNotification();
        if (shouldStop)
        {
            try { StopForeground(true); } catch { }
            try { StopSelf(); } catch { }
            return StartCommandResult.NotSticky;
        }

        _tickTimer ??= new Timer(_ => SafeUpdate(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
        return StartCommandResult.Sticky;
    }
    
    public override void OnTaskRemoved(AndroidContent.Intent? rootIntent)
    {
        try
        {
            TryStopPlayback();
            StopForeground(true);
            StopSelf();
        }
        catch { }

        base.OnTaskRemoved(rootIntent);
    }

    public override void OnDestroy()
    {
        _tickTimer?.Dispose();
        _tickTimer = null;
        
        try
        {
            if (_mediaSession != null)
            {
                _mediaSession.Active = false;
                _mediaSession.Release();
                _mediaSession.Dispose();
                _mediaSession = null;
            }
        }
        catch { }
        
        base.OnDestroy();
    }

    private void SafeUpdate()
    {
        try { TryUpdateNotification(); } 
        catch { /* never crash */ }
    }

    private void EnsureChannel()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.O) return;

        var nm = (NotificationManager?)GetSystemService(NotificationService);
        if (nm == null) return;

        var ch = new NotificationChannel(ChannelId, "Playback", NotificationImportance.Default)
        {
            LockscreenVisibility = NotificationVisibility.Public,
            Description = "Playback controls"
        };
        
        // keep it silent (important!)
        ch.SetSound(null, null);
        ch.EnableVibration(false);
        ch.EnableLights(false);

        nm.CreateNotificationChannel(ch);
    }

    private bool TryUpdateNotification()
    {
        // Pull state from your DI singletons
        IPlaybackEngine? player = null;
        IPlaybackQueue? queue = null;

        try
        {
            player = AppServices.GetRequired<IPlaybackEngine>();
            queue  = AppServices.GetRequired<IPlaybackQueue>();
        }
        catch
        {
            return false;
        }

        var t = player.Current;
        if (t == null)
        {
            return false;
        }
        
        // ✅ This is what makes system controls behave like Spotify
        UpdateMediaSession(player);

        var title  = string.IsNullOrWhiteSpace(t.Title) ? "Unknown title" : t.Title;
        var artist = string.IsNullOrWhiteSpace(t.Artist) ? "Unknown artist" : t.Artist;

        // You may need to adjust these depending on your engine API:
        // durationMs/positionMs should be best-effort.
        var duration = Math.Max(0, player.DurationSeconds);
        var position = Math.Max(0, player.PositionSeconds);
        var isPlaying  = player.IsPlaying;
        
        // Tap notification body -> open app
        var openIntent = new AndroidContent.Intent(this, typeof(MainActivity));
        openIntent.AddFlags(AndroidContent.ActivityFlags.SingleTop | AndroidContent.ActivityFlags.ClearTop | AndroidContent.ActivityFlags.NewTask);
        var openPending = PendingIntent.GetActivity(
            this, 100,
            openIntent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable
        );

        // Actions
        var prevPending = PendingIntent.GetBroadcast(this, 201,
            new AndroidContent.Intent(this, typeof(PlaybackActionReceiver)).SetAction(ActionPrev),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var playPausePending = PendingIntent.GetBroadcast(this, 202,
            new AndroidContent.Intent(this, typeof(PlaybackActionReceiver)).SetAction(ActionPlayPause),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var nextPending = PendingIntent.GetBroadcast(this, 203,
            new AndroidContent.Intent(this, typeof(PlaybackActionReceiver)).SetAction(ActionNext),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var exitPending = PendingIntent.GetBroadcast(this, 204,
            new AndroidContent.Intent(this, typeof(PlaybackActionReceiver)).SetAction(ActionExit),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var playPauseIcon = isPlaying 
            ? global::Android.Resource.Drawable.IcMediaPause 
            : global::Android.Resource.Drawable.IcMediaPlay;
        var playPauseTitle = isPlaying ? "Pause" : "Play";
        
        var cover = AndroidGraphics.BitmapFactory.DecodeResource(Resources, Resource.Drawable.logo_player);

        var builder = new NotificationCompat.Builder(this, ChannelId)
            .SetSmallIcon(global::Android.Resource.Drawable.IcMenuGallery)
            .SetLargeIcon(cover)
            .SetContentTitle(title)
            .SetContentText(artist)
            .SetContentIntent(openPending)
            .SetOngoing(isPlaying)
            .SetAutoCancel(false)
            .SetSilent(true)
            .SetOnlyAlertOnce(true)
            .SetShowWhen(false)
            .SetForegroundServiceBehavior(NotificationCompat.ForegroundServiceImmediate)
            .SetCategory(NotificationCompat.CategoryService)
            .SetVisibility(NotificationCompat.VisibilityPublic)
            .AddAction(global::Android.Resource.Drawable.IcMediaPrevious, "Prev", prevPending)
            .AddAction(playPauseIcon, playPauseTitle, playPausePending)
            .AddAction(global::Android.Resource.Drawable.IcMediaNext, "Next", nextPending)
            .AddAction(global::Android.Resource.Drawable.IcMenuCloseClearCancel, "Close", exitPending);

        
        builder.SetPriority((int)NotificationPriority.Max);

        // Progress (if we have duration)
        if (duration > 0)
            builder.SetProgress(duration, Math.Min(position, duration), false);

        // Media style (AndroidX)
        var style = new AndroidXMedia.NotificationCompat.MediaStyle()
            .SetMediaSession(_mediaSession!.SessionToken)
            .SetShowActionsInCompactView(0, 1, 2); // Prev, Play/Pause, Next

        builder.SetStyle(style);
        var notification = builder.Build();
        
        if (isPlaying)
        {
            notification.Flags |= NotificationFlags.OngoingEvent;
            notification.Flags |= NotificationFlags.NoClear;
        }
        else
        {
            notification.Flags &= ~NotificationFlags.NoClear;
        }

        try
        {
            StartForeground(NotificationId, notification);
        }
        catch (global::Android.App.ForegroundServiceStartNotAllowedException)
        {
            // Can't update to foreground now; stop safely
            return false;
        }
        catch
        {
            return false;
        }

        return true;
    }
    
    private void TryStopPlayback()
    {
        try
        {
            var engine = AppServices.GetRequired<IPlaybackEngine>();
            _ = engine.StopAsync(); // best-effort
        }
        catch { }
    }
    
    private Notification BuildPlaceholderNotification()
    {
        EnsureChannel();
        
        var cover = AndroidGraphics.BitmapFactory.DecodeResource(Resources, Resource.Drawable.icon);

        var n = new NotificationCompat.Builder(this, ChannelId)
            .SetSmallIcon(global::Android.Resource.Drawable.IcMenuGallery)
            .SetLargeIcon(cover)
            .SetContentTitle("Stupify")
            .SetContentText("Preparing playback…")
            .SetOnlyAlertOnce(true)
            .SetShowWhen(false)
            .SetOngoing(true)
            .SetAutoCancel(false)
            .SetSilent(true)
            .Build();

        
        return n;
    }
    
    private void UpdateMediaSession(IPlaybackEngine player)
    {
        if (_mediaSession == null) return;

        try
        {
            // 1) Metadata (title/artist/duration)
            var t = player.Current;
            if (t != null)
            {
                var md = new MediaMetadataCompat.Builder()
                    .PutString(MediaMetadataCompat.MetadataKeyTitle, t.Title ?? "")
                    .PutString(MediaMetadataCompat.MetadataKeyArtist, t.Artist ?? "")
                    .PutLong(MediaMetadataCompat.MetadataKeyDuration, Math.Max(0, player.DurationSeconds) * 1000L)
                    .Build();

                _mediaSession.SetMetadata(md);
            }

            // 2) Playback state (this is what “pins” the system media UI)
            var actions =
                PlaybackStateCompat.ActionPlay |
                PlaybackStateCompat.ActionPause |
                PlaybackStateCompat.ActionPlayPause |
                PlaybackStateCompat.ActionSkipToNext |
                PlaybackStateCompat.ActionSkipToPrevious |
                PlaybackStateCompat.ActionStop |
                PlaybackStateCompat.ActionSeekTo;

            var state = player.IsPlaying
                ? PlaybackStateCompat.StatePlaying
                : PlaybackStateCompat.StatePaused;
            
            var posMs = Math.Max(0, player.PositionSeconds) * 1000L;

            var psBuilder = new PlaybackStateCompat.Builder()
                .SetActions(actions)
                .SetState(
                    state,
                    posMs,
                    player.IsPlaying ? 1.0f : 0.0f
                );

            // Add a custom “Close” action (shows in system media controls on many devices)
            var closeAction = new PlaybackStateCompat.CustomAction.Builder(
                    ActionClose,
                    "Close",
                    global::Android.Resource.Drawable.IcMenuCloseClearCancel
                )
                .Build();

            psBuilder.AddCustomAction(closeAction);

            _mediaSession.SetPlaybackState(psBuilder.Build());

            // Active only if we have a track
            _mediaSession.Active = (player.Current != null);
        }
        catch
        {
            // never crash
        }
    }
    
    private sealed class StupifyMediaSessionCallback : MediaSessionCompat.Callback
    {
        private readonly WeakReference<PlaybackNotificationService> _svc;

        public StupifyMediaSessionCallback(PlaybackNotificationService svc)
        {
            _svc = new WeakReference<PlaybackNotificationService>(svc);
        }

        public override void OnPlay()
        {
            try
            {
                var engine = AppServices.GetRequired<IPlaybackEngine>();
                _ = engine.TogglePauseAsync(); // if you don’t have PlayAsync, replace with TogglePauseAsync or ResumeAsync
            }
            catch { }

            RequestRefresh();
        }

        public override void OnPause()
        {
            try
            {
                var engine = AppServices.GetRequired<IPlaybackEngine>();
                _ = engine.TogglePauseAsync(); // if you don’t have PauseAsync, replace with TogglePauseAsync
            }
            catch { }

            RequestRefresh();
        }

        public override void OnSkipToNext()
        {
            try
            {
                var queue = AppServices.GetRequired<IPlaybackQueue>();
                _ = queue.NextAsync();
            }
            catch { }

            RequestRefresh();
        }

        public override void OnSkipToPrevious()
        {
            try
            {
                var queue = AppServices.GetRequired<IPlaybackQueue>();
                _ = queue.PreviousAsync();
            }
            catch { }

            RequestRefresh();
        }

        public override void OnStop()
        {
            // Stop playback + close notification/service + (optional) exit app
            try
            {
                var closer = AppServices.GetRequired<IAppCloser>();
                closer.ExitApp();
            }
            catch
            {
                // fallback: at least stop playback
                try
                {
                    var engine = AppServices.GetRequired<IPlaybackEngine>();
                    _ = engine.StopAsync();
                }
                catch { }
            }
        }
        
        public override void OnSeekTo(long pos)
        {
            // pos is milliseconds
            try
            {
                var engine = AppServices.GetRequired<IPlaybackEngine>();

                // If you want to clamp:
                var dur = engine.DurationSeconds;
                var targetSeconds = (int)Math.Max(0, pos / 1000L);

                if (dur > 0 && targetSeconds > dur)
                    targetSeconds = dur;

                _ = engine.SeekAsync(targetSeconds);
            }
            catch { }

            RequestRefresh();
        }

        public override void OnCustomAction(string? action, Bundle? extras)
        {
            if (action == ActionClose)
            {
                try
                {
                    var closer = AppServices.GetRequired<IAppCloser>();
                    
                    closer.StopPlayback();
                    closer.FlushReporter();
                    closer.StopWidget();
                    closer.KillApp();
                }
                catch
                {
                    try
                    {
                        var closer = AppServices.GetRequired<IAppCloser>();
                        closer.ExitApp();
                    }
                    catch { }
                }

                // ✅ IMPORTANT: we're exiting; do NOT refresh notification/session state
                return;
            }

            RequestRefresh();
        }

        private void RequestRefresh()
        {
            if (!_svc.TryGetTarget(out var svc))
                return;

            try
            {
                var update = new AndroidContent.Intent(svc, typeof(PlaybackNotificationService))
                    .SetAction(PlaybackNotificationService.ActionUpdate);

                AndroidX.Core.Content.ContextCompat.StartForegroundService(svc, update);
            }
            catch
            {
                // ignore; service may be stopping
            }
        }
    }
}