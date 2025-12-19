using JF91.Stupify.App.Core.Abstractions.Track;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Models;
using JF91.Stupify.App.Infrastructure.Extensions;

namespace JF91.Stupify.App.Infrastructure.Http;

public sealed class TracksApiClient : ITracksApi
{
    private readonly HttpClient _http;
    private const string ListRoute = "api/tracks/list";
    private const string GetByIdRoute = "api/tracks/get-by-id?id={0}";

    public TracksApiClient(HttpClient http) => _http = http;

    public Task<ServiceResponse<List<TrackDto>>> ListAsync(TrackListRequestDto request, CancellationToken ct = default)
        => ApiClient.GetAsync<List<TrackDto>>(_http, BuildListUrl(request), ct);

    public Task<ServiceResponse<TrackDto>> GetByIdAsync(int id, CancellationToken ct = default)
        => ApiClient.GetAsync<TrackDto>(_http, string.Format(GetByIdRoute, id), ct);

    private static string BuildListUrl(TrackListRequestDto r)
    {
        // basic query builder (expand later)
        var qs = new List<string>
        {
            $"page={r.Page}",
            $"pageSize={r.PageSize}"
        };
        if (!string.IsNullOrWhiteSpace(r.Query)) qs.Add($"query={Uri.EscapeDataString(r.Query)}");
        if (!string.IsNullOrWhiteSpace(r.SortBy)) qs.Add($"sortBy={Uri.EscapeDataString(r.SortBy)}");
        if (!string.IsNullOrWhiteSpace(r.SortDir)) qs.Add($"sortDir={Uri.EscapeDataString(r.SortDir)}");

        return $"{ListRoute}?{string.Join("&", qs)}";
    }
}