using JF91.Stupify.App.Core.Abstractions.Platform;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Desktop.Playback;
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
        services.AddSingleton<IDeviceInfo, DesktopDeviceInfo>();
        services.AddSingleton<IAudioOutput, DesktopVlcAudioOutput>();

        return services;
    }
}