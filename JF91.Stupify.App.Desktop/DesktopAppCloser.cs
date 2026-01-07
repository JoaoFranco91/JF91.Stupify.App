using Avalonia;
using JF91.Stupify.App.Core.Abstractions.App;

namespace JF91.Stupify.App.Desktop;

public sealed class DesktopAppCloser : IAppCloser
{
    public void ExitApp()
    {
        // Works for classic desktop lifetime
        (Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)
            ?.Shutdown();
    }
}