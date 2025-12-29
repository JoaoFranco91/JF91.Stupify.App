using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.Abstractions.Platform;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.iOS.Helpers;
using JF91.Stupify.App.iOS.Playback;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.iOS;

public static class iOSServiceCollectionExtensions
{
    public static IServiceCollection AddiOSPlatform(this IServiceCollection services)
    {
        AppServices.Build(services =>
        {
            services.AddSingleton<ITokenStore, IosTokenStore>();
            services.AddSingleton<IDeviceInfo, IosDeviceInfo>();
            services.AddSingleton<IAudioOutput, IosAvPlayerAudioOutput>();
            services.AddSingleton<IPlaybackSettingsStore, IosPlaybackSettingsStore>();
            services.AddSingleton<IShareService, IosShareService>();
        });
        
        // TODO next phases:
        // services.AddSingleton<IAudioOutput, iOSAudioOutput>();

        return services;
    }
}