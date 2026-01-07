using JF91.Stupify.App.Android.PlayerWidget;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.App;

namespace JF91.Stupify.App.Android;

public sealed class AndroidAppCloser : IAppCloser
{
    public void ExitApp()
    {
        try { AppServices.GetRequired<IMiniPlayerNotifier>().Hide(); } catch { }
        
        var act = MainActivity.Instance;
        if (act is null) return;

        act.FinishAndRemoveTask(); // fully closes the task
        act.FinishAffinity();      // fallback / extra safety
    }
}