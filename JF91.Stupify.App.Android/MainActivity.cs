using System.Threading.Tasks;
using Android.App;
using Android.Content.PM;
using Avalonia;
using Avalonia.Android;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.Android;

[Activity
(
    Label = "JF91.Stupify.App.Android",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode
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
}