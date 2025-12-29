using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Avalonia;
using Avalonia.Android;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Services;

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
    private PlaybackReporter? _reporter;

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
    
    protected override void OnResume()
    {
        base.OnResume();
        AppServices.GetRequired<AppLifecycleSync>().OnForeground();
    }

    protected override void OnPause()
    {
        // fire-and-forget, but don't crash UI
        _ = SafeBackgroundFlushAsync();
        base.OnPause();
    }

    protected override void OnStop()
    {
        _ = SafeBackgroundFlushAsync();
        base.OnStop();
    }

    protected override void OnDestroy()
    {
        // App closing: best-effort flush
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
        base.OnCreate(savedInstanceState);
        HandleIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (intent != null)
            HandleIntent(intent);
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