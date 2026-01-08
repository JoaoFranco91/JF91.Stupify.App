using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.App;
using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.Abstractions.Platform;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.iOS.Helpers;
using JF91.Stupify.App.iOS.Playback;
using JF91.Stupify.App.iOS.PlayerWidget;
using JF91.Stupify.App.iOS.Sharing;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.iOS;

public static class IosServiceCollectionExtensions
{
    public static IServiceCollection AddiOSPlatform(this IServiceCollection services)
    {
        services.AddSingleton<IAppCloser, IosAppCloser>();
        services.AddSingleton<ITokenStore, IosTokenStore>();
        services.AddSingleton<IDeviceInfo, IosDeviceInfo>();
        services.AddSingleton<IAudioOutput, IosAvPlayerAudioOutput>();
        services.AddSingleton<IPlaybackSettingsStore, IosPlaybackSettingsStore>();
        services.AddSingleton<IShareService, IosShareService>();
        
        // ✅ Mini-player on iOS (Now Playing)
        services.AddSingleton<IMiniPlayerNotifier, IosMiniPlayerNotifier>();
        services.AddSingleton<IosMiniPlayerSync>();

        return services;
    }
}