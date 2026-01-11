using Java.Lang;
using JF91.Stupify.App.Android.PlayerWidget;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.App;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.Android;

public sealed class AndroidAppCloser : IAppCloser
{
    public void ExitApp
    (
        bool stopPlayback = true, 
        bool flushReporter = true, 
        bool stopWidget = true, 
        bool killApp = true
    )
    {
        // Stop Playback
        if (stopPlayback) StopPlayback();
        
        // Flush Reporter
        if (flushReporter) FlushReporter();

        // Stop Widget
        if (stopWidget) StopWidget();

        // Kill App
        if (killApp) KillApp();
    }

    public void StopPlayback()
    {
        try
        {
            var engine = AppServices.GetRequired<IPlaybackEngine>();
            _ = engine.StopAsync();
        }
        catch { }
    }

    public void FlushReporter()
    {
        try
        {
            var reporter = AppServices.GetRequired<PlaybackReporter>();
            _ = reporter.FlushAsync();
        }
        catch { }
    }

    public void StopWidget()
    {
        try
        {
            AppServices.GetRequired<IMiniPlayerNotifier>().Hide();
        }
        catch { }
    }

    public void KillApp()
    {
        try
        {
            // kill process
            //System.Diagnostics.Process.GetCurrentProcess().Kill();
        
            var act = MainActivity.Instance;
            act?.FinishAndRemoveTask();

            JavaSystem.Exit(0);
        }
        catch { }
    }
}