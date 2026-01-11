using Avalonia;
using JF91.Stupify.App.Core.Abstractions.App;

namespace JF91.Stupify.App.Desktop;

public sealed class DesktopAppCloser : IAppCloser
{
    public void ExitApp(bool stopPlayback = true, bool flushReporter = true, bool stopWidget = true, bool killApp = true)
    {
        // Works for classic desktop lifetime
        (Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)
            ?.Shutdown();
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