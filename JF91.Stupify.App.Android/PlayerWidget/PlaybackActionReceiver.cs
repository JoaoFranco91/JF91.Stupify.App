using System;
using Android.App;
using Android.Content;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.App;
using JF91.Stupify.App.Core.Abstractions.Playback;

namespace JF91.Stupify.App.Android.PlayerWidget;

[BroadcastReceiver(Enabled = true, Exported = false)]
[IntentFilter(new[]
{
    PlaybackNotificationService.ActionPlayPause,
    PlaybackNotificationService.ActionNext,
    PlaybackNotificationService.ActionPrev,
    PlaybackNotificationService.ActionExit
})]
public sealed class PlaybackActionReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent?.Action is null) return;

        try
        {
            var player = AppServices.GetRequired<IPlaybackEngine>();
            var queue  = AppServices.GetRequired<IPlaybackQueue>();
            var closer = AppServices.GetRequired<IAppCloser>();
            var mini   = AppServices.GetRequired<IMiniPlayerNotifier>();

            switch (intent.Action)
            {
                case PlaybackNotificationService.ActionPlayPause:
                    _ = player.TogglePauseAsync();
                    break;

                case PlaybackNotificationService.ActionNext:
                    _ = queue.NextAsync();
                    break;

                case PlaybackNotificationService.ActionPrev:
                    _ = queue.PreviousAsync();
                    break;

                case PlaybackNotificationService.ActionExit:
                    // 1) remove notification/service
                    mini.Hide();
                    // 2) fully exit app
                    closer.ExitApp();
                    break;
            }

            // Ask service to refresh UI immediately
            context?.Let(ctx =>
            {
                var update = new Intent(ctx, typeof(PlaybackNotificationService))
                    .SetAction(PlaybackNotificationService.ActionUpdate);
                AndroidX.Core.Content.ContextCompat.StartForegroundService(ctx, update);
            });
        }
        catch
        {
            // never crash
        }
    }
}

internal static class AndroidExtensions
{
    public static void Let(this Context ctx, Action<Context> act) => act(ctx);
}