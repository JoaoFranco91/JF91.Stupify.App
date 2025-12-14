using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.Android;

public static class AndroidServiceCollectionExtensions
{
    public static IServiceCollection AddAndroidPlatform(this IServiceCollection services)
    {
        // TODO next phases:
        // services.AddSingleton<ITokenStore, AndroidTokenStore>();
        // services.AddSingleton<IAudioOutput, AndroidAudioOutput>();

        return services;
    }
}