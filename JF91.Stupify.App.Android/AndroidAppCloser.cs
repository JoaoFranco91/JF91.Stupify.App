using JF91.Stupify.App.Android.PlayerWidget;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.App;
using JF91.Stupify.App.Core.Abstractions.Playback;

namespace JF91.Stupify.App.Android;

public sealed class AndroidAppCloser : IAppCloser
{
    public void ExitApp()
    {
        // ✅ stop playback first
        try
        {
            var engine = AppServices.GetRequired<IPlaybackEngine>();
            engine.StopAsync().GetAwaiter().GetResult();
        }
        catch { }

        // stop widget/service
        try
        {
            AppServices.GetRequired<IMiniPlayerNotifier>().Hide();
        } 
        catch { }
        
        // kill process
        //System.Diagnostics.Process.GetCurrentProcess().Kill();
        
        var act = MainActivity.Instance;
        act?.FinishAndRemoveTask();

        Java.Lang.JavaSystem.Exit(0);
    }
}