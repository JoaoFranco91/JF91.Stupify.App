using JF91.Stupify.App.Android.PlayerWidget;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.App;

namespace JF91.Stupify.App.Android;

public sealed class AndroidAppCloser : IAppCloser
{
    public void ExitApp()
    {
        // Tell activity lifecycle not to re-show notification while finishing
        MainActivity.IsExiting = true;

        // Always stop widget/service first
        try { AppServices.GetRequired<IMiniPlayerNotifier>().Hide(); } catch { }

        var act = MainActivity.Instance;
        if (act is null) return;

        act.FinishAndRemoveTask();
        act.FinishAffinity();
    }
}