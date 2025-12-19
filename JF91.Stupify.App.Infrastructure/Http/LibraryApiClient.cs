using System.Net.Http.Json;
using JF91.Stupify.App.Core.Abstractions.Library;
using JF91.Stupify.App.Core.Models;
using JF91.Stupify.App.Infrastructure.Extensions;

namespace JF91.Stupify.App.Infrastructure.Http;

public sealed class LibraryApiClient : ILibraryApi
{
    private readonly HttpClient _http;

    public LibraryApiClient(HttpClient http) => _http = http;

    public async Task<ServiceResponse<string>> ScanAsync(CancellationToken ct = default)
    {
        var resp = await _http.PostAsync(Routes.Routes.LibraryScan, content: null, ct);
        return await resp.ReadServiceResponseAsync<string>(ct);
    }

    public async Task<ServiceResponse<string>> CleanupAsync(DateTimeOffset scanStartedAtUtc, CancellationToken ct = default)
    {
        var url = QueryStringExtensions.Add(Routes.Routes.LibraryCleanup, ("scanStartedAtUtc", scanStartedAtUtc.ToString("o")));
        var resp = await _http.PostAsync(url, content: null, ct);
        return await resp.ReadServiceResponseAsync<string>(ct);
    }
}