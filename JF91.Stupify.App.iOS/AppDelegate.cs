using Foundation;
using UIKit;
using Avalonia;
using Avalonia.Controls;
using Avalonia.iOS;
using Avalonia.Media;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.iOS;

// The UIApplicationDelegate for the application. This class is responsible for launching the 
// User Interface of the application, as well as listening (and optionally responding) to 
// application events from iOS.
[Register("AppDelegate")]
#pragma warning disable CA1711 // Identifiers should not have incorrect suffix
public partial class AppDelegate : AvaloniaAppDelegate<App>
#pragma warning restore CA1711 // Identifiers should not have incorrect suffix
{
    private PlaybackReporter? _reporter;

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        AppServices.Build(services =>
        {
            services.AddiOSPlatform();
        });

        // Cache reporter once DI is built
        TryResolveReporter();

        return base.CustomizeAppBuilder(builder)
            .WithInterFont();
    }
    
    public override void OnActivated(UIApplication application)
    {
        base.OnActivated(application);
        AppServices.GetRequired<AppLifecycleSync>().OnForeground();
    }

    public override void OnResignActivation(UIApplication application)
    {
        // App becomes inactive (lock screen, call, etc.)
        TryFlush();
        base.OnResignActivation(application);
    }

    public override void DidEnterBackground(UIApplication application)
    {
        _ = SafeBackgroundFlushAsync();
        base.DidEnterBackground(application);
    }
    
    public override void WillResignActive(UIApplication application)
    {
        _ = SafeBackgroundFlushAsync();
        base.WillResignActive(application);
    }

    public override void WillTerminate(UIApplication application)
    {
        // App terminating (best effort)
        TryFlush();
        base.WillTerminate(application);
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
            // never crash
        }
    }
    
    public override bool OpenUrl(UIApplication app, NSUrl url, NSDictionary options)
    {
        try
        {
            var inbox = AppServices.GetRequired<IDeepLinkInbox>();
            _ = inbox.ReceiveAsync(url.AbsoluteString);
        }
        catch { }
        return true;
    }
}