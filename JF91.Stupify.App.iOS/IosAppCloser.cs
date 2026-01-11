using JF91.Stupify.App.Core.Abstractions.App;
using JF91.Stupify.App.Core.Abstractions.Playback;
using UIKit;

namespace JF91.Stupify.App.iOS;

// App Store Safe Version
public sealed class IosAppCloser : IAppCloser
{
    private readonly IPlaybackEngine _engine;

    public IosAppCloser(IPlaybackEngine engine)
        => _engine = engine;

    public void ExitApp(bool stopPlayback = true, bool flushReporter = true, bool stopWidget = true, bool killApp = true)
    {
        // App Store-safe: stop playback and let the user close the app normally.
        UIApplication.SharedApplication.BeginInvokeOnMainThread(() =>
        {
            try { _ = _engine.StopAsync(); } catch { }
        });
    }

    public void StopPlayback()
    {
        throw new System.NotImplementedException();
    }

    public void FlushReporter()
    {
        throw new System.NotImplementedException();
    }

    public void StopWidget()
    {
        throw new System.NotImplementedException();
    }

    public void KillApp()
    {
        throw new System.NotImplementedException();
    }
}

// Non App Store Not Safe Version
// public sealed class IosAppCloser : IAppCloser
// {
//     public void ExitApp()
//     {
//         // iOS does not allow apps to programmatically terminate themselves in a supported way.
//         // Best user-respecting equivalent: move the app to background.
//         UIApplication.SharedApplication.BeginInvokeOnMainThread(() =>
//         {
//             try
//             {
//                 // This uses a private selector; it is widely used, but technically not "public API".
//                 // If you want App Store-safe behavior, we can instead just close the overlay and stop playback.
//                 var sel = new ObjCRuntime.Selector("suspend");
//                 if (UIApplication.SharedApplication.RespondsToSelector(sel))
//                 {
//                     UIApplication.SharedApplication.PerformSelector(sel, null, 0);
//                 }
//             }
//             catch
//             {
//                 // best effort
//             }
//         });
//     }
// }