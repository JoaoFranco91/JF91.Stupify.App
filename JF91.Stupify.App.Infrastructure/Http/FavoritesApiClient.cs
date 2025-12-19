using JF91.Stupify.App.Core.Abstractions.Favorite;
using JF91.Stupify.App.Core.DTOs.Favorite;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Infrastructure.Http;

public sealed class FavoritesApi : IFavoritesApi
{
    private readonly HttpClient _http;
    private const string ToggleRoute = "api/favorites/toggle";
    private const string IsFavRoute = "api/favorites/is-favorite?trackId={0}";
    private const string ListRoute = "api/favorites/list";

    public FavoritesApi(HttpClient http) => _http = http;

    public Task<ServiceResponse<FavoriteStateDto>> ToggleAsync(int trackId, CancellationToken ct = default)
        => ApiClient.PostAsync<FavoriteStateDto>(_http, ToggleRoute, new FavoriteToggleRequestDto { TrackId = trackId }, ct);

    public Task<ServiceResponse<FavoriteStateDto>> IsFavoriteAsync(int trackId, CancellationToken ct = default)
        => ApiClient.GetAsync<FavoriteStateDto>(_http, string.Format(IsFavRoute, trackId), ct);
    
    public Task<ServiceResponse<List<FavoriteTrackDto>>> ListAsync(FavoriteListRequestDto request, CancellationToken ct = default)
        => ApiClient.GetAsync<List<FavoriteTrackDto>>(_http, BuildListUrl(request), ct);

    private static string BuildListUrl(FavoriteListRequestDto r)
    {
        var qs = new List<string> { $"page={r.Page}", $"pageSize={r.PageSize}" };
        if (!string.IsNullOrWhiteSpace(r.SortBy)) qs.Add($"sortBy={Uri.EscapeDataString(r.SortBy)}");
        if (!string.IsNullOrWhiteSpace(r.SortDir)) qs.Add($"sortDir={Uri.EscapeDataString(r.SortDir)}");
        return $"{ListRoute}?{string.Join("&", qs)}";
    }
}