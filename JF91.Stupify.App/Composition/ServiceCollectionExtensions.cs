using JF91.Stupify.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.Composition;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddStupifyShared(this IServiceCollection services)
    {
        // ViewModels
        services.AddTransient<MainViewModel>(); // temporary until we replace it with Boot/Login/Shell VMs

        // TODO (next phases):
        // - services.AddInfrastructure(...)
        // - services.AddPlayer(...)
        // - services.AddNavigation(...)
        // - services.AddApiClients(...)

        return services;
    }
}