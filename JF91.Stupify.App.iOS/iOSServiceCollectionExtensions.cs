using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.iOS;

public static class iOSServiceCollectionExtensions
{
    public static IServiceCollection AddiOSPlatform(this IServiceCollection services)
    {
        // TODO next phases:
        // services.AddSingleton<ITokenStore, iOSTokenStore>();
        // services.AddSingleton<IAudioOutput, iOSAudioOutput>();

        return services;
    }
}