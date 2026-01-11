using System.Threading.Tasks;
using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Avalonia;
using Avalonia.Android;
using JF91.Stupify.App.Android.PlayerWidget;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Core.Abstractions.Shell;
using JF91.Stupify.App.Services;
using JF91.Stupify.App.ViewModels;

[assembly: UsesPermission(Android.Manifest.Permission.ForegroundService)]
[assembly: UsesPermission(Android.Manifest.Permission.ForegroundServiceMediaPlayback)]

namespace JF91.Stupify.App.Android;

[Activity
(
    Label = "JF91.Stupify.App.Android",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode
)]
[IntentFilter(
    new[] { "android.intent.action.VIEW" },
    Categories = new[] { "android.intent.category.DEFAULT", "android.intent.category.BROWSABLE" },
    DataScheme = "stupify"
)]
public class MainActivity : AvaloniaMainActivity<App>
{
    const int RequestPostNotificationsCode = 5001;
    
    public static MainActivity? Instance { get; private set; }
    private PlaybackReporter? _reporter;
    private bool _foregroundStarted;
    
    private volatile bool _userLeaving;
    public static volatile bool IsExiting; // set when user confirmed Exit

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        // 🔑 Build DI here, where Context exists
        AppServices.Build(services =>
        {
            services.AddAndroidServices(this);
        });

        // Cache reporter (safe: DI exists now)
        TryResolveReporter();

        return base.CustomizeAppBuilder(builder)
            .WithInterFont();
    }
    
    private void EnsureNotificationPermission()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.Tiramisu)
            return;

        if (ContextCompat.CheckSelfPermission(this, Manifest.Permission.PostNotifications) == Permission.Granted)
            return;

        ActivityCompat.RequestPermissions(
            this,
            new[] { Manifest.Permission.PostNotifications },
            RequestPostNotificationsCode
        );
    }
    
    protected override void OnUserLeaveHint()
    {
        base.OnUserLeaveHint();
        _userLeaving = true; // Home/Recents
    }
    
    protected override void OnResume()
    {
        base.OnResume();

        IsExiting = false; // in case process survived

        AppServices.GetRequired<AndroidMiniPlayerSync>().OnForegrounded();
        AppServices.GetRequired<AppLifecycleSync>().OnForeground();

        try { AppServices.GetRequired<IMiniPlayerNotifier>().Hide(); } catch { }
        
        // ✅ IMPORTANT: re-trigger app “startup” after returning / reopening
        try
        {
            var shell = AppServices.GetRequired<IShellNavigator>() as ShellViewModel;
            shell?.Start(); // safe to call repeatedly after Step 2
        }
        catch { }
    }

    protected override void OnPause()
    {
        try
        {
            // Only show widget if the user is leaving the app (Home/Recents),
            // NOT when we're exiting (Back->Yes) and NOT on random pauses.
            if (_userLeaving && !IsFinishing && !IsChangingConfigurations && !IsExiting)
            {
                var player = AppServices.GetRequired<IPlaybackEngine>();
                var mini   = AppServices.GetRequired<IMiniPlayerNotifier>();

                if (player.Current != null)
                    mini.ShowOrUpdate();
                else
                    mini.Hide();
            }
        }
        catch { }

        // Reset
        _userLeaving = false;

        // IMPORTANT: permission prompts / dialogs can pause your activity.
        // Don't treat every pause as "app background".
        // Move background work to OnStop (below).

        base.OnPause();
    }

    protected override void OnStop()
    {
        try
        {
            // ✅ If the activity is finishing (Back->Exit / task removed), do not re-show widget
            if (IsFinishing || IsExiting)
            {
                AppServices.GetRequired<IMiniPlayerNotifier>().Hide(); // hide only
            }
            else
            {
                // Now it's truly background (not just paused by a dialog)
                AppServices.GetRequired<AndroidMiniPlayerSync>().OnBackgrounded();
            }

            _ = SafeBackgroundFlushAsync();
        }
        catch { }

        base.OnStop();
    }

    protected override void OnDestroy()
    {
        try
        {
            // If the Activity is actually finishing (not rotation, not normal pause),
            // ensure the widget/service is stopped.
            if (IsFinishing || IsExiting)
            {
                try
                {
                    var engine = AppServices.GetRequired<IPlaybackEngine>();
                    
                    if (engine.IsPlaying)
                        _ = engine.StopAsync();
                }
                catch { }
                
                AppServices.GetRequired<IMiniPlayerNotifier>().Hide();
            }
        }
        catch { }

        if (ReferenceEquals(Instance, this))
            Instance = null;

        TryFlush();
        base.OnDestroy();
    }
    private void TryResolveReporter()
    {
        if (_reporter != null) return;
        try { _reporter = AppServices.GetRequired<PlaybackReporter>(); }
        catch { /* ignore */ }
    }
    
    private void TryFlush()
    {
        try
        {
            TryResolveReporter();
            _ = _reporter?.FlushAsync();
        }
        catch { /* ignore */ }
    }
    
    private static async Task SafeBackgroundFlushAsync()
    {
        try
        {
            await AppServices.GetRequired<AppLifecycleSync>().OnBackgroundAsync();
        }
        catch
        {
            // never crash on lifecycle
        }
    }
    
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Instance = this;
        base.OnCreate(savedInstanceState);
        EnsureNotificationPermission(); // ✅ THIS is what triggers the prompt on Android 13+
        HandleIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (intent != null)
            HandleIntent(intent);
    }
    
    public override void OnBackPressed()
    {
        try
        {
            // Forward back to ShellViewModel
            var shell = AppServices.GetRequired<IShellNavigator>() as ShellViewModel;
            if (shell != null)
            {
                // must run on UI thread
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    shell.HandleSystemBack();
                });

                return; // consume back
            }
        }
        catch
        {
            // ignore and fall back
        }

        base.OnBackPressed();
    }
    private void HandleIntent(Intent intent)
    {
        var data = intent.DataString;
        if (string.IsNullOrWhiteSpace(data))
            return;

        try
        {
            var inbox = AppServices.GetRequired<IDeepLinkInbox>();
            _ = inbox.ReceiveAsync(data);
        }
        catch { }
    }
}