using System;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.Composition;

public static class AppServices
{
    public static IServiceProvider Provider { get; private set; } = default!;

    public static void Build(Action<IServiceCollection>? platformConfigure = null)
    {
        var services = new ServiceCollection();

        // 1) Shared registrations
        services.AddStupifyShared();

        // 2) Platform registrations (Android/iOS inject here)
        platformConfigure?.Invoke(services);

        Provider = services.BuildServiceProvider();
    }

    public static T GetRequired<T>() where T : notnull => Provider.GetRequiredService<T>();
}