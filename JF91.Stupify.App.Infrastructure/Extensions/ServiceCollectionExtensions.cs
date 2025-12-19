using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.Abstractions.Favorite;
using JF91.Stupify.App.Core.Abstractions.Library;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.Abstractions.Streaming;
using JF91.Stupify.App.Core.Abstractions.Track;
using JF91.Stupify.App.Infrastructure.Http;
using JF91.Stupify.App.Infrastructure.Models;
using JF91.Stupify.App.Infrastructure.Streaming;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddStupifyInfrastructure(this IServiceCollection services, ApiOptions options)
    {
        services.AddSingleton(options);
        services.AddTransient<AuthHeaderHandler>();
        services.AddSingleton<IStreamUrlBuilder, StreamUrlBuilder>();

        // typed auth client
        services.AddHttpClient<IAuthApi, AuthApiClient>(http =>
        {
            http.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(30);
        })
        .AddHttpMessageHandler<AuthHeaderHandler>();

        services.AddHttpClient<ITracksApi, TracksApiClient>(http =>
        {
            http.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
        }).AddHttpMessageHandler<AuthHeaderHandler>();

        services.AddHttpClient<IFavoritesApi, FavoritesApi>(http =>
        {
            http.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
        }).AddHttpMessageHandler<AuthHeaderHandler>();

        services.AddHttpClient<IPlaybackApi, PlaybackApiClient>(c =>
        {
            c.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            c.Timeout = TimeSpan.FromSeconds(30);
        }).AddHttpMessageHandler<AuthHeaderHandler>();
        
        services.AddHttpClient<IPlaylistsApi, PlaylistsApiClient>(c =>
        {
            c.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            c.Timeout = TimeSpan.FromSeconds(30);
        }).AddHttpMessageHandler<AuthHeaderHandler>();

        services.AddHttpClient<ILibraryApi, LibraryApiClient>(c =>
        {
            c.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            c.Timeout = TimeSpan.FromSeconds(30);
        }).AddHttpMessageHandler<AuthHeaderHandler>();

        return services;
    }
}