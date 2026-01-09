using JF91.Stupify.App.Android.PlayerWidget;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.App;
using JF91.Stupify.App.Core.Abstractions.Playback;

namespace JF91.Stupify.App.Android;

public sealed class AndroidAppCloser : IAppCloser
{
    public void ExitApp()
    {
        // Tell activity lifecycle not to re-show notification while finishing
        MainActivity.IsExiting = true;
        
        // ✅ stop playback first
        try
        {
            var engine = AppServices.GetRequired<IPlaybackEngine>();
            _ = engine.StopAsync();
        }
        catch { }

        // stop widget/service
        try { AppServices.GetRequired<IMiniPlayerNotifier>().Hide(); } catch { }

        var act = MainActivity.Instance;
        if (act is null) return;

        act.FinishAndRemoveTask();
        act.FinishAffinity();
    }
}