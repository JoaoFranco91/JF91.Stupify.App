using Android.Content;
using JF91.Stupify.App.Android.Helpers;
using JF91.Stupify.App.Android.Playback;
using JF91.Stupify.App.Android.PlayerWidget;
using JF91.Stupify.App.Android.Sharing;
using JF91.Stupify.App.Core.Abstractions.App;
using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.Abstractions.Platform;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.Android;

public static class AndroidServiceCollectionExtensions
{
    public static IServiceCollection AddAndroidServices
    (
        this IServiceCollection services,
        Context context
    )
    {
        services.AddSingleton<IAppCloser, AndroidAppCloser>();
        services.AddSingleton<ITokenStore>(_ => new AndroidTokenStore(context));
        services.AddSingleton<IPlaybackSettingsStore>(_ => new AndroidPlaybackSettingsStore(context));
        services.AddSingleton<IDeviceInfo>(_ => new AndroidDeviceInfo(context));
        services.AddSingleton<IAudioOutput>(_ => new AndroidMediaPlayerAudioOutput(context));
        services.AddSingleton<IShareService>(_ => new AndroidShareService(context));
        services.AddSingleton<IMiniPlayerNotifier>(_ => new AndroidMiniPlayerNotifier(context));
        services.AddSingleton<AndroidMiniPlayerSync>();

        return services;
    }
}