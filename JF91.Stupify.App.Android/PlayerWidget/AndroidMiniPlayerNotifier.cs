using Android.Content;

namespace JF91.Stupify.App.Android.PlayerWidget;

public sealed class AndroidMiniPlayerNotifier : IMiniPlayerNotifier
{
    private readonly Context _context;

    public AndroidMiniPlayerNotifier(Context context) => _context = context;

    public void ShowOrUpdate()
    {
        var intent = new Intent(_context, typeof(PlaybackNotificationService));
        intent.SetAction(PlaybackNotificationService.ActionUpdate);

        // StartForegroundService required on modern Android when starting foreground
        AndroidX.Core.Content.ContextCompat.StartForegroundService(_context, intent);
    }

    public void Hide()
    {
        var intent = new Intent(_context, typeof(PlaybackNotificationService));
        intent.SetAction(PlaybackNotificationService.ActionStop);

        // ✅ For stop, do NOT startForegroundService.
        _context.StartService(intent);
        // alternatively:
        // _context.StopService(new Intent(_context, typeof(PlaybackNotificationService)));
    }
}