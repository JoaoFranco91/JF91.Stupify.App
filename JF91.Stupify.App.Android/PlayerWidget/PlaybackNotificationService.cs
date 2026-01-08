using System;
using System.Threading;
using Android.App;
using AndroidContent = Android.Content;
using Android.OS;
using AndroidX.Core.App;
using Android.Support.V4.Media;
using Android.Support.V4.Media.Session;
using AndroidXMedia = AndroidX.Media.App;
using JF91.Stupify.App.Composition;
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

    private Timer? _tickTimer;
    
    private bool _foregroundStarted;

    public override void OnCreate()
    {
        base.OnCreate();
        EnsureChannel();
        
        _mediaSession ??= new MediaSessionCompat(this, "StupifySession")
        {
            Active = true
        };
    }

    public override IBinder? OnBind(AndroidContent.Intent? intent) => null;

    public override StartCommandResult OnStartCommand(AndroidContent.Intent? intent, StartCommandFlags flags, int startId)
    {
        var action = intent?.Action;

        // 1) Always enter foreground immediately (placeholder notification is fine)
        if (!_foregroundStarted)
        {
            StartForeground(NotificationId, BuildPlaceholderNotification());
            _foregroundStarted = true;
        }

        // 2) Handle stop after we're in foreground (safe)
        if (action == ActionStop)
        {
            StopForeground(true);
            StopSelf();
            return StartCommandResult.NotSticky;
        }

        // 3) Now update to the real content (or decide to stop)
        var shouldStop = !TryUpdateNotification();  // returns false if no track / DI not ready
        if (shouldStop)
        {
            StopForeground(true);
            StopSelf();
            return StartCommandResult.NotSticky;
        }

        // 4) Start timer only when we actually keep running
        _tickTimer ??= new Timer(_ => SafeUpdate(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
        return StartCommandResult.Sticky;
    }
    
    public override void OnTaskRemoved(AndroidContent.Intent? rootIntent)
    {
        try
        {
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
        base.OnDestroy();
    }

    private void SafeUpdate()
    {
        try { TryUpdateNotification(); } catch { /* never crash */ }
    }

    private void EnsureChannel()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.O) return;

        var nm = (NotificationManager?)GetSystemService(NotificationService);
        if (nm == null) return;

        var ch = new NotificationChannel(ChannelId, "Playback", NotificationImportance.Low)
        {
            Description = "Playback controls",
            LockscreenVisibility = NotificationVisibility.Public
        };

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

        var title  = string.IsNullOrWhiteSpace(t.Title) ? "Unknown title" : t.Title;
        var artist = string.IsNullOrWhiteSpace(t.Artist) ? "Unknown artist" : t.Artist;

        // You may need to adjust these depending on your engine API:
        // durationMs/positionMs should be best-effort.
        var durationMs = (int)Math.Max(0, player.DurationSeconds); // implement/get from engine
        var positionMs = (int)Math.Max(0, player.PositionSeconds); // implement/get from engine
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

        var builder = new NotificationCompat.Builder(this, ChannelId)
            .SetSmallIcon(global::Android.Resource.Drawable.IcMenuGallery) // adjust if needed
            .SetContentTitle(title)
            .SetContentText(artist)
            .SetContentIntent(openPending)
            .SetOngoing(isPlaying) // “sticky” while playing
            .SetOnlyAlertOnce(true)
            .SetShowWhen(false)
            .SetCategory(NotificationCompat.CategoryTransport)
            .SetVisibility((int)NotificationVisibility.Public)
            .AddAction(global::Android.Resource.Drawable.IcMediaPrevious, "Prev", prevPending)
            .AddAction(playPauseIcon, playPauseTitle, playPausePending)
            .AddAction(global::Android.Resource.Drawable.IcMediaNext, "Next", nextPending)
            .AddAction(global::Android.Resource.Drawable.IcMenuCloseClearCancel, "Close", exitPending);
        
        builder.SetPriority((int)NotificationPriority.Max);

        // Progress (if we have duration)
        if (durationMs > 0)
            builder.SetProgress(durationMs, Math.Min(positionMs, durationMs), false);

        // Media style (AndroidX)
        var style = new AndroidXMedia.NotificationCompat.MediaStyle()
            .SetMediaSession(_mediaSession!.SessionToken)
            .SetShowActionsInCompactView(0, 1, 2); // Prev, Play/Pause, Next

        builder.SetStyle(style);
        var notification = builder.Build();

        // ✅ safest for foreground updates:
        StartForeground(NotificationId, notification);

        return true;
    }
    
    private Notification BuildPlaceholderNotification()
    {
        EnsureChannel();

        return new NotificationCompat.Builder(this, ChannelId)
            .SetSmallIcon(global::Android.Resource.Drawable.IcMenuGallery)
            .SetContentTitle("Stupify")
            .SetContentText("Preparing playback…")
            .SetOnlyAlertOnce(true)
            .SetShowWhen(false)
            .SetOngoing(false)
            .Build();
    }
}