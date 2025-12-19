using System.Net.Http.Json;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Playback;
using JF91.Stupify.App.Core.Models;
using JF91.Stupify.App.Infrastructure.Extensions;
using JF91.Stupify.App.Infrastructure.Models;

namespace JF91.Stupify.App.Infrastructure.Http;

public sealed class PlaybackApiClient : IPlaybackApi
{
    private readonly HttpClient _http;

    public PlaybackApiClient(HttpClient http) => _http = http;

    public Task<ServiceResponse<bool>> ProgressAsync(PlaybackProgressRequestDto request, CancellationToken ct = default)
        => ApiClient.PutAsync<bool>(_http, "api/playback/progress", request, ct);

    public Task<ServiceResponse<PlaybackResumeDto>> ResumeAsync(string? deviceId = null, CancellationToken ct = default)
    {
        var qs = string.IsNullOrWhiteSpace(deviceId) ? "" : $"?deviceId={Uri.EscapeDataString(deviceId)}";
        return ApiClient.GetAsync<PlaybackResumeDto>(_http, "api/playback/resume" + qs, ct);
    }

    public Task<ServiceResponse<List<PlaybackRecentItemDto>>> RecentAsync(PlaybackRecentRequestDto request, CancellationToken ct = default)
        => ApiClient.GetAsync<List<PlaybackRecentItemDto>>(_http, $"api/playback/recent?page={request.Page}&pageSize={request.PageSize}", ct);
}