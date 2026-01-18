using JF91.Stupify.App.Core.Abstractions.App;
using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.Abstractions.Platform;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Desktop.Playback;
using JF91.Stupify.App.Desktop.Sharing;
using JF91.Stupify.App.Dev;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.Desktop;

public static class DesktopServiceCollectionExtensions
{
    public static IServiceCollection AddDesktopServices
    (
        this IServiceCollection services
    )
    {
        services.AddSingleton<ITokenStore>(_ => new DesktopTokenStore("Stupify"));
        services.AddSingleton<IAppCloser, DesktopAppCloser>();
        services.AddSingleton<IDeviceInfo, DesktopDeviceInfo>();
        services.AddSingleton<IAudioOutput, DesktopVlcAudioOutput>();
        services.AddSingleton<IPlaybackSettingsStore>(_ => new DesktopPlaybackSettingsStore("Stupify"));
        
        // default fallback
        services.AddSingleton<IShareService>(sp =>
            new DesktopShareService(() =>
            {
                // Try to find any visible window
                var app = Avalonia.Application.Current;
                var lifetime = app?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime;
                return lifetime?.MainWindow;
            })
        );

        return services;
    }
}