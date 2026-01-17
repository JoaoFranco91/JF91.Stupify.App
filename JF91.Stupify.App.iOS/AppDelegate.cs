using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.iOS;
using Foundation;
using JF91.Stupify.App;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.iOS;
using JF91.Stupify.App.iOS.PlayerWidget;
using JF91.Stupify.App.Services;
using UIKit;

[Register("AppDelegate")]
public partial class AppDelegate : AvaloniaAppDelegate<App>
{
    private PlaybackReporter? _reporter;

    private NSObject? _didBecomeActiveObs;
    private NSObject? _willResignActiveObs;
    private NSObject? _didEnterBackgroundObs;
    private NSObject? _willTerminateObs;

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        AppServices.Build(services =>
        {
            services.AddiOSPlatform(); // (fixed below)
        });

        TryResolveReporter();
        HookiOSLifecycle();

        return base.CustomizeAppBuilder(builder)
            .WithInterFont();
    }

    private void HookiOSLifecycle()
    {
        // Avoid double hook if CustomizeAppBuilder called again
        _didBecomeActiveObs?.Dispose();
        _willResignActiveObs?.Dispose();
        _didEnterBackgroundObs?.Dispose();
        _willTerminateObs?.Dispose();

        _didBecomeActiveObs = NSNotificationCenter.DefaultCenter.AddObserver(
            UIApplication.DidBecomeActiveNotification,
            _ =>
            {
                try
                {
                    AppServices.GetRequired<AppLifecycleSync>().OnForeground();
                    AppServices.GetRequired<IosMiniPlayerSync>().OnForegrounded();
                }
                catch { }
            });

        _willResignActiveObs = NSNotificationCenter.DefaultCenter.AddObserver(
            UIApplication.WillResignActiveNotification,
            _ =>
            {
                try { AppServices.GetRequired<IosMiniPlayerSync>().OnBackgrounded(); } catch { }
                TryFlush();
            });

        _didEnterBackgroundObs = NSNotificationCenter.DefaultCenter.AddObserver(
            UIApplication.DidEnterBackgroundNotification,
            (NSNotification n) =>
            {
                try { AppServices.GetRequired<IosMiniPlayerSync>().OnBackgrounded(); } catch { }
                _ = SafeBackgroundFlushAsync();
            });

        _willTerminateObs = NSNotificationCenter.DefaultCenter.AddObserver(
            UIApplication.WillTerminateNotification,
            (NSNotification n) =>
            {
                TryFlush();
            });
    }

    private void TryResolveReporter()
    {
        if (_reporter != null) return;
        try { _reporter = AppServices.GetRequired<PlaybackReporter>(); } catch { }
    }

    private void TryFlush()
    {
        try
        {
            TryResolveReporter();
            _ = _reporter?.FlushAsync();
        }
        catch { }
    }

    private static async Task SafeBackgroundFlushAsync()
    {
        try { await AppServices.GetRequired<AppLifecycleSync>().OnBackgroundAsync(); }
        catch { }
    }

    // Universal Links handler (https://stupifyapp.com/track/15)
    // We export the ObjC selector instead of overriding a virtual method.
    [Export("application:continueUserActivity:restorationHandler:")]
    public bool ContinueUserActivity(
        UIApplication application,
        NSUserActivity userActivity,
        UIApplicationRestorationHandler restorationHandler)
    {
        try
        {
            var url = userActivity?.WebPageUrl;
            if (url != null)
            {
                var inbox = AppServices.GetRequired<IDeepLinkInbox>();
                _ = inbox.ReceiveAsync(url.AbsoluteString);
                return true;
            }
        }
        catch { }

        return false;
    }

    // Keep your custom scheme handler (stupify://...)
    [Export("application:openURL:options:")]
    public bool OpenUrl(UIApplication app, NSUrl url, NSDictionary options)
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
