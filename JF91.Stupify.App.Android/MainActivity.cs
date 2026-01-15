using System;
using System.Threading.Tasks;
using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Avalonia;
using Avalonia.Android;
using AndroidNet = Android.Net;
using JF91.Stupify.App.Android.PlayerWidget;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.App;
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
    Label = "Stupify",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTask,
    ScreenOrientation = ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode
)]
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "https",
    DataHost = "stupifyapp.com",
    DataPathPrefix = "/track",
    AutoVerify = true
)]
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "https",
    DataHost = "stupifyapp.com",
    DataPathPrefix = "/playlist",
    AutoVerify = true
)]
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "https",
    DataHost = "www.stupifyapp.com",
    DataPathPrefix = "/track",
    AutoVerify = true
)]
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "https",
    DataHost = "www.stupifyapp.com",
    DataPathPrefix = "/playlist",
    AutoVerify = true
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

                try
                {
                    var closer = AppServices.GetRequired<IAppCloser>();
                    
                    closer.FlushReporter();
                    closer.StopWidget();
                    closer.KillApp();
                }
                catch { }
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
            var normalized = NormalizeToStupifyUri(data);

            var inbox = AppServices.GetRequired<IDeepLinkInbox>();
            _ = inbox.ReceiveAsync(normalized);
        }
        catch { }
    }

    private static string NormalizeToStupifyUri(string raw)
    {
        if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri))
            return raw;

        // already your scheme
        if (uri.Scheme.Equals("stupify", StringComparison.OrdinalIgnoreCase))
            return raw;

        // map your web URLs into the internal stupify:// format
        if (uri.Scheme is "https" or "http")
        {
            // only your domain
            if (!uri.Host.Equals("stupifyapp.com", StringComparison.OrdinalIgnoreCase) &&
                !uri.Host.Equals("www.stupifyapp.com", StringComparison.OrdinalIgnoreCase))
                return raw;

            var path = uri.AbsolutePath.Trim('/'); // e.g. "track/11"
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (segments.Length >= 2 && segments[0].Equals("track", StringComparison.OrdinalIgnoreCase))
            {
                return $"stupify://track/{segments[1]}";
            }

            if (segments.Length >= 2 && segments[0].Equals("playlist", StringComparison.OrdinalIgnoreCase))
            {
                // keep jt if present
                var q = AndroidNet.Uri.Parse(uri.ToString());
                var jt = q.GetQueryParameter("jt");

                return string.IsNullOrWhiteSpace(jt)
                    ? $"stupify://playlist?id={segments[1]}"
                    : $"stupify://playlist?id={segments[1]}&jt={AndroidNet.Uri.Encode(jt)}";
            }
        }

        return raw;
    }
}