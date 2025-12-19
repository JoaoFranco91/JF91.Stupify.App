using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Platform;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Dev;
using JF91.Stupify.App.Infrastructure.Extensions;
using JF91.Stupify.App.Infrastructure.Models;
using JF91.Stupify.App.Services;
using JF91.Stupify.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.Composition;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddStupifyShared(this IServiceCollection services)
    {
        // Session
        services.AddSingleton<AuthSession>();
        
        // Temporary token store (until platform implementations)
        services.AddSingleton<ITokenStore, InMemoryTokenStore>();
        
        // Core services
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IPlaybackEngine, PlaybackEngine>();
        services.AddSingleton<IPlaybackQueue, PlaybackQueue>();
        services.AddSingleton<IPlaylistsRefreshBus, PlaylistsRefreshBus>();

        services.AddSingleton<PlaybackReporter>();
        services.AddSingleton<PlaybackResumeService>();
        services.AddSingleton<PlaybackReporter>();
        services.AddSingleton<AppLifecycleSync>();
        services.AddSingleton<AppHostViewModel>();
        
        // Add backend clients
        services.AddStupifyInfrastructure(new ApiOptions
        {
            BaseUrl = "http://192.168.1.91:5141"
        });

        // ViewModels
        services.AddTransient<BootViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<CreateAccountViewModel>();
        services.AddTransient<ShellViewModel>();
        services.AddTransient<LibraryViewModel>();
        services.AddTransient<FavoritesViewModel>();
        services.AddTransient<PlaylistsViewModel>();
        services.AddTransient<PlaylistDetailsViewModel>();
        services.AddSingleton<NowPlayingViewModel>();
        services.AddSingleton<IPlayerViewModelFactory, PlayerViewModelFactory>();
        services.AddTransient<PlayerViewModel>();
        services.AddTransient<RecentViewModel>();
        services.AddTransient<UpNextViewModel>();
        services.AddTransient<ProfileViewModel>();
        
        services.AddSingleton<AddToPlaylistOverlayViewModel>();
        services.AddTransient<TrackSearchOverlayViewModel>();
        services.AddTransient<PlaylistMembersOverlayViewModel>();
        services.AddTransient<PlaylistInvitesOverlayViewModel>();

        return services;
    }
}